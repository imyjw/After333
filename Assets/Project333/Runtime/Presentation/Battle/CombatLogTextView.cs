using System.Collections;
using System.Collections.Generic;
using Project333.Runtime.Presentation.Hand;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.OwnedCards;
using Project333.Runtime.Presentation.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    public sealed class CombatLogTextView : MonoBehaviour
    {
        private const float DefaultTopEdgeMargin = 14f;
        private const float DefaultSpacingBelowOpponentHand = 15.5f;
        private const float DefaultSpacingRightOfPlayerTiles = 20f;
        private const float TopCenterWidthShareForCombatLog = 0.38f;
        private const float MinTopLeftCombatLogWidth = 240f;
        private const float CompactRowSpacing = 2f;
        private const float CompactRowTopPadding = 4f;
        private const float MaxCompactRowWidth = 392f;
        private const float MinCompactRowWidth = 220f;
        private const float ScreenRightMargin = 16f;
        private const float ExpandBottomHandSafeMargin = 210f;
        private const float ExpandHeightMultiplier = 2.15f;
        private const float ExpandMinHeightBoost = 190f;
        private const float ScrolledUpThreshold = 0.03f;

        private static readonly string[] KoreanFontCandidates =
        {
            "Malgun Gothic",
            "맑은 고딕",
            "Noto Sans CJK KR",
            "Noto Sans KR",
            "Arial Unicode MS",
        };

        private static readonly Color JumpButtonBgColor = new Color(.08f, .16f, .28f, .72f);
        private static readonly Color JumpButtonUnreadBgColor = new Color(.11f, .25f, .44f, .80f);
        private static readonly Color JumpButtonBorderColor = new Color(.48f, .76f, .98f, .54f);
        private static readonly Color JumpButtonUnreadBorderColor = new Color(.60f, .88f, 1f, .82f);
        private static readonly Color JumpButtonGlowColor = new Color(.02f, .08f, .16f, .42f);
        private static readonly Color JumpButtonUnreadGlowColor = new Color(.18f, .52f, .90f, .44f);
        private static readonly Color JumpButtonSheenColor = new Color(.75f, .90f, 1f, .11f);
        private static readonly Color JumpButtonUnreadSheenColor = new Color(.78f, .93f, 1f, .16f);
        private static readonly Color JumpButtonArrowColor = new Color(.56f, .82f, 1f, .82f);
        private static readonly Color JumpButtonUnreadArrowColor = new Color(.70f, .93f, 1f, .96f);
        private static readonly Color ScrollFadeColor = new Color(.03f, .05f, .09f, .72f);
        private static readonly Color MiniScrollbarThumbColor = new Color(.53f, .77f, .96f, .88f);
        private static readonly Color FrameBackdropColor = new Color(.018f, .043f, .087f, .88f);
        private static readonly Color FrameBorderColor = new Color(.45f, .65f, .84f, .84f);
        private const float JumpButtonArrowBaseY = 2.5f;
        private const float ScrollFadeHeight = 8f;
        private const float MiniScrollbarWidth = 3f;
        private const float MiniScrollbarFadeHoldSeconds = 1.1f;
        private const float MiniScrollbarFadeOutSeconds = 0.45f;
        private const float OuterFramePadding = 4f;

        private static TMP_FontAsset s_runtimeKoreanFontAsset;
        private static bool s_runtimeFontResolutionAttempted;

        [SerializeField] private TMP_Text _text;
        [SerializeField] private TMP_FontAsset _koreanFontAsset;
        [SerializeField] private ScrollRect _scrollRect;
        [SerializeField] private OpponentHandPresenter _opponentHandPresenter;
        [SerializeField] private BoardPresenter _boardPresenter;
        // Retained for Battle_VSlice.unity serialization and legacy layout test reflection compatibility
        // after combat log moved beside the opponent hand (2026-12-04).
#pragma warning disable CS0414
        [SerializeField] private float _spacingBelowOpponentHand = DefaultSpacingBelowOpponentHand;
#pragma warning restore CS0414
        [SerializeField] private float _spacingRightOfPlayerTiles = DefaultSpacingRightOfPlayerTiles;
        [SerializeField] private float _topEdgeMargin = DefaultTopEdgeMargin;
        [SerializeField, Min(0f)] private float _contentBottomPadding = 12f;
        [TextArea(4, 12)]
        [SerializeField] private string _fallbackText = "전투 기록이 없습니다.";

        private Coroutine _scrollToBottomCoroutine;
        private string _lastRawLog;
        [SerializeField] private BattleBootstrapper _battleBootstrapper;
        private CombatLogHoldTarget _holdTarget;
        private RectTransform _rowContainer;
        private readonly List<CombatLogRowItemView> _rowPool = new List<CombatLogRowItemView>();
        private readonly CombatLogCompactRowIncrementalBuilder _compactRowBuilder = new CombatLogCompactRowIncrementalBuilder();
        private readonly Dictionary<string, CombatLogRowItemView> _activeRowsByStableKey = new Dictionary<string, CombatLogRowItemView>(System.StringComparer.Ordinal);
        private readonly List<CombatLogRowItemView> _orderedRowWorkList = new List<CombatLogRowItemView>();
        private readonly List<CombatLogRowItemView> _unclaimedRowWorkList = new List<CombatLogRowItemView>();
        private readonly List<string> _lastRowKeys = new List<string>();
        private readonly List<float> _lastRowHeights = new List<float>();
        private readonly HashSet<string> _seenRowKeys = new HashSet<string>();
        private readonly HashSet<string> _collapsedTurnKeys = new HashSet<string>();
        private bool _hasInitialCompactRender;
        private CanvasGroup _legacyTextCanvasGroup;
        private bool _showingCompactRows;
        private float _lastCompactContentHeight;

        // Height expand state (driven by Settings -> After333CombatLogSettings.IsExpanded)
        private float _collapsedViewportHeight = -1f;
        private float _defaultViewportWidth = -1f;

        // #2 Jump-to-latest floating button state
        private Button _jumpToLatestButton;
        private RectTransform _jumpToLatestRect;
        private Image _jumpToLatestBg;
        private Image _jumpToLatestBorder;
        private Image _jumpToLatestGlow;
        private Image _jumpToLatestSheen;
        private Image _jumpToLatestArrow;
        private RectTransform _jumpToLatestArrowRect;
        private TMP_Text _jumpToLatestLabel;
        private int _unreadRowsWhileScrolledUp;
        private bool _scrollListenerBound;

        // #1 Top/bottom scroll fades + auto-hiding mini scrollbar
        private Image _topScrollFade;
        private RectTransform _topScrollFadeRect;
        private Image _bottomScrollFade;
        private RectTransform _bottomScrollFadeRect;
        private Image _miniScrollbarThumb;
        private RectTransform _miniScrollbarThumbRect;
        private float _miniScrollbarVisibleUntil;

        // #3 Subtle glass outer frame around the combat log scroll viewport
        private Image _frameBackdrop;
        private RectTransform _frameBackdropRect;
        private Image _frameBorder;
        private RectTransform _frameBorderRect;

        // #6 Collapse / hide combat log mini toggle
        // #8 Cached layout signature to avoid per-frame LateUpdate layout churn
        private bool _hasLayoutSignature;
        private Vector2Int _lastScreenSize;
        private Vector2 _lastParentSize;
        private Vector3 _lastPlayerRightWorld;
        private bool _lastHadPlayerRight;
        private Vector3 _lastOpponentLeftWorld;
        private bool _lastHadOpponentLeft;
        private bool _lastAppliedExpanded;
        private bool _isOutcomeReviewOverrideActive;

        private bool EffectiveIsHidden => !_isOutcomeReviewOverrideActive && After333CombatLogSettings.IsHidden;
        private bool EffectiveIsExpanded => _isOutcomeReviewOverrideActive || After333CombatLogSettings.IsExpanded;

        public RectTransform CompactRowContainer => _rowContainer;
        public bool IsExpanded => EffectiveIsExpanded;
        public Button JumpToLatestButton => _jumpToLatestButton;
        public Image TopScrollFade => _topScrollFade;
        public Image BottomScrollFade => _bottomScrollFade;
        public Image MiniScrollbarThumb => _miniScrollbarThumb;
        public Image OuterFrameBackdrop => _frameBackdrop;
        public Image OuterFrameBorder => _frameBorder;
        public bool IsLogHidden => EffectiveIsHidden;
        public bool IsOutcomeReviewOverrideActive => _isOutcomeReviewOverrideActive;
        public int UnreadRowsWhileScrolledUp => _unreadRowsWhileScrolledUp;
        internal int CompactRowSegmentsReusedCount => _compactRowBuilder.SegmentsReusedCount;
        internal int CompactRowSegmentsBuiltCount => _compactRowBuilder.SegmentsBuiltCount;
        public int ActiveCompactRowCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < _rowPool.Count; i++)
                    if (_rowPool[i] != null && _rowPool[i].gameObject.activeSelf) count++;
                return count;
            }
        }

        public void BindHistorySource(BattleBootstrapper source) => _battleBootstrapper = source;

        private void EnsureHoldTarget()
        {
            if (_text == null) return;
            if (_battleBootstrapper == null && UnityEngine.Application.isPlaying)
                _battleBootstrapper = FindFirstObjectByType<BattleBootstrapper>();
            _holdTarget = _text.GetComponent<CombatLogHoldTarget>();
            if (_holdTarget == null && UnityEngine.Application.isPlaying)
                _holdTarget = _text.gameObject.AddComponent<CombatLogHoldTarget>();
            if (_holdTarget != null)
            {
                _holdTarget.Bind(_text, _battleBootstrapper);
                _text.raycastTarget = true;
            }
        }

        private void OnDisable()
        {
            After333CombatLogSettings.Changed -= HandleCombatLogSettingsChanged;
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            BattleOutcomeBannerView.CombatLogReviewStateChanged -= HandleOutcomeReviewStateChanged;
            _isOutcomeReviewOverrideActive = false;
            if (_holdTarget != null) _holdTarget.CancelHold();
            SetOverlayButtonsVisible(false);
        }

        private void OnDestroy()
        {
            After333CombatLogSettings.Changed -= HandleCombatLogSettingsChanged;
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            BattleOutcomeBannerView.CombatLogReviewStateChanged -= HandleOutcomeReviewStateChanged;
            _isOutcomeReviewOverrideActive = false;
            if (_holdTarget != null) _holdTarget.CancelHold();
            _compactRowBuilder.Clear();
            UnbindScrollListener();
            if (_jumpToLatestButton != null) Destroy(_jumpToLatestButton.gameObject);
            if (_topScrollFade != null) Destroy(_topScrollFade.gameObject);
            if (_bottomScrollFade != null) Destroy(_bottomScrollFade.gameObject);
            if (_miniScrollbarThumb != null) Destroy(_miniScrollbarThumb.gameObject);
            if (_frameBackdrop != null) Destroy(_frameBackdrop.gameObject);
            if (_frameBorder != null) Destroy(_frameBorder.gameObject);
        }

        private void Awake()
        {
            EnsureScrollArea();
            ApplyRightOfPlayerTilesBelowOpponentHandLayout(force: true);
            ApplyKoreanFont();
        }

        private void OnEnable()
        {
            After333CombatLogSettings.Changed -= HandleCombatLogSettingsChanged;
            After333CombatLogSettings.Changed += HandleCombatLogSettingsChanged;
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            After333Localization.LanguageChanged += HandleLanguageChanged;
            BattleOutcomeBannerView.CombatLogReviewStateChanged -= HandleOutcomeReviewStateChanged;
            BattleOutcomeBannerView.CombatLogReviewStateChanged += HandleOutcomeReviewStateChanged;
            _isOutcomeReviewOverrideActive = BattleOutcomeBannerView.IsAnyReviewingCombatLog;
            EnsureScrollArea();
            ApplyHiddenVisibilityState();
            ApplyRightOfPlayerTilesBelowOpponentHandLayout(force: true);
            ApplyKoreanFont();
        }

        private void HandleOutcomeReviewStateChanged(bool reviewing)
        {
            SetOutcomeReviewOverride(reviewing);
        }

        public void SetOutcomeReviewOverride(bool active)
        {
            if (this == null)
            {
                return;
            }

            if (_isOutcomeReviewOverrideActive == active)
            {
                return;
            }

            var wasHidden = EffectiveIsHidden;
            var wasExpanded = EffectiveIsExpanded;
            _isOutcomeReviewOverrideActive = active;
            var nowHidden = EffectiveIsHidden;
            var nowExpanded = EffectiveIsExpanded;

            // If leaving outcome review changes neither visibility nor expanded height (user already had
            // visible+expanded enabled), avoid redundant layout/row rebuilds.
            if (!active && wasHidden == nowHidden && wasExpanded == nowExpanded)
            {
                return;
            }

            _compactRenderCacheValid = false;
            _hasLayoutSignature = false;

            if (_text == null)
            {
                return;
            }

            EnsureScrollArea();
            ApplyHiddenVisibilityState();
            if (EffectiveIsHidden)
            {
                return;
            }

            ApplyRightOfPlayerTilesBelowOpponentHandLayout(force: true);
            if (_battleBootstrapper != null && !string.IsNullOrEmpty(_battleBootstrapper.CombatLogText))
            {
                if (!_showingCompactRows)
                {
                    SetLog(_battleBootstrapper.CombatLogText);
                }
                else
                {
                    RenderCompactCardRows();
                }

                if (active && _scrollRect != null)
                {
                    var viewportRect = _scrollRect.viewport != null
                        ? _scrollRect.viewport
                        : (RectTransform)_scrollRect.transform;
                    if (_showingCompactRows && _rowContainer != null)
                    {
                        SnapCompactRowsToBottom(viewportRect);
                        if (UnityEngine.Application.isPlaying) QueueScrollToBottom();
                    }
                }
            }
            else
            {
                SyncOverlayControlPositions();
                RefreshJumpToLatestButton();
            }
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            if (this == null || _text == null)
            {
                return;
            }

            if (!EffectiveIsHidden && _showingCompactRows && _battleBootstrapper != null)
            {
                RenderCompactCardRows();
            }

            RefreshJumpToLatestButton();
        }

        private string FallbackText => After333Localization.LocalizeAuthored(_fallbackText, "battle.log_empty");

        private void HandleCombatLogSettingsChanged()
        {
            if (this == null || _text == null)
            {
                return;
            }

            ApplyHiddenVisibilityState();
            if (EffectiveIsHidden)
            {
                return;
            }

            ApplyRightOfPlayerTilesBelowOpponentHandLayout(force: true);
            if (_showingCompactRows && _battleBootstrapper != null)
            {
                RenderCompactCardRows();
            }
            else
            {
                SyncOverlayControlPositions();
                RefreshJumpToLatestButton();
            }
        }

        private void LateUpdate()
        {
            if (!UnityEngine.Application.isPlaying)
            {
                return;
            }

            if (_isOutcomeReviewOverrideActive && !BattleOutcomeBannerView.IsAnyReviewingCombatLog)
            {
                SetOutcomeReviewOverride(false);
            }

            ApplyRightOfPlayerTilesBelowOpponentHandLayout(force: false);
            UpdateJumpButtonArrowFloat();
            UpdateMiniScrollbarFade();
        }

        private void UpdateMiniScrollbarFade()
        {
            if (_miniScrollbarThumb == null || !_miniScrollbarThumb.gameObject.activeSelf) return;
            var now = Time.unscaledTime;
            var remaining = _miniScrollbarVisibleUntil - now;
            if (remaining >= 0f)
            {
                if (_miniScrollbarThumb.color != MiniScrollbarThumbColor)
                {
                    _miniScrollbarThumb.color = MiniScrollbarThumbColor;
                }
                return;
            }

            var fadeT = Mathf.Clamp01(1f + remaining / MiniScrollbarFadeOutSeconds);
            if (fadeT <= 0.01f)
            {
                _miniScrollbarThumb.gameObject.SetActive(false);
                return;
            }

            _miniScrollbarThumb.color = new Color(
                MiniScrollbarThumbColor.r,
                MiniScrollbarThumbColor.g,
                MiniScrollbarThumbColor.b,
                MiniScrollbarThumbColor.a * fadeT);
        }

        private void UpdateJumpButtonArrowFloat()
        {
            if (_jumpToLatestArrowRect == null || _jumpToLatestButton == null || !_jumpToLatestButton.gameObject.activeSelf)
            {
                return;
            }

            var bob = Mathf.Sin(Time.unscaledTime * 3.6f) * 0.75f;
            _jumpToLatestArrowRect.anchoredPosition = new Vector2(0f, JumpButtonArrowBaseY + bob);
        }

        public void SetLog(string logText)
        {
            if (_text == null)
            {
                return;
            }

            EnsureScrollArea();
            ApplyRightOfPlayerTilesBelowOpponentHandLayout(force: false);
            ApplyKoreanFont();
            EnsureHoldTarget();
            var useCompactRows = _battleBootstrapper != null &&
                                 logText == _battleBootstrapper.CombatLogText &&
                                 _scrollRect != null;
            if (useCompactRows)
            {
                if (CanSkipCompactRowRender(logText))
                {
                    return;
                }

                // In Play Mode compact rows replace the hidden legacy TMP text completely; skip
                // splitting & styling all 99 lines into an invisible TMP mesh on every append.
                if (!UnityEngine.Application.isPlaying)
                {
                    _text.text = FormatInteractiveLog(logText);
                }
                else if (!string.IsNullOrEmpty(_text.text))
                {
                    _text.text = string.Empty;
                }

                _lastRawLog = logText;
                RenderCompactCardRows();
                if (!_showingCompactRows && UnityEngine.Application.isPlaying)
                {
                    _text.text = FormatInteractiveLog(logText);
                }
                return;
            }

            var formatted = FormatInteractiveLog(logText);
            DeactivateCompactCardRows();
            if (_text.text == formatted) { _lastRawLog = logText; return; }
            var followBottom = string.IsNullOrEmpty(_text.text) || _scrollRect == null || _scrollRect.verticalNormalizedPosition <= .02f;
            var previousRawLog = _lastRawLog;
            var removedHeight = followBottom ? 0f : MeasureTrimmedLeadingHeight(previousRawLog, logText);
            var previousTopOffset = !followBottom && _scrollRect != null && _scrollRect.content != null
                ? _scrollRect.content.anchoredPosition.y : 0f;
            _text.text = formatted;
            _lastRawLog = logText;
            if (followBottom)
            {
                if (_holdTarget == null || !_holdTarget.IsHolding) QueueScrollToBottom();
                return;
            }

            // Bug 2026-11-30: while the player reads older lines, new entries trim the oldest ones,
            // which slid the text being read away, and the content never grew to fit the new lines.
            KeepReadingPosition(previousTopOffset - removedHeight);
        }

        private bool _compactRenderCacheValid;
        private int _cachedCompactEntryCount;
        private long _cachedCompactLastEntrySeq;
        private string _cachedCompactRawLog;
        private int _cachedCompactCollapsedVersion;
        private int _cachedCompactWidthKey;
        private int _cachedCompactScaleKey;
        private int _cachedCompactOpacityKey;
        private GameLanguage _cachedCompactLanguage;
        private bool _cachedCompactExpanded;
        private int _collapsedTurnVersion;

        internal int CompactRowRebuildCount { get; private set; }

        private bool CanSkipCompactRowRender(string rawLog)
        {
            if (!_compactRenderCacheValid || !_showingCompactRows || _battleBootstrapper == null)
            {
                return false;
            }

            var entries = _battleBootstrapper.CombatLogEntries;
            var entryCount = entries != null ? entries.Count : 0;
            var lastEntry = entryCount > 0 ? entries[entryCount - 1] : null;
            var lastSeq = lastEntry != null ? lastEntry.Sequence : -1L;
            var widthKey = Mathf.RoundToInt(ComputeCompactRowWidth());
            var scaleKey = Mathf.RoundToInt(After333CombatLogSettings.TextScale * 100f);
            var opacityKey = Mathf.RoundToInt(After333CombatLogSettings.BackgroundOpacityScale * 100f);
            return entryCount == _cachedCompactEntryCount &&
                   lastSeq == _cachedCompactLastEntrySeq &&
                   _collapsedTurnVersion == _cachedCompactCollapsedVersion &&
                   widthKey == _cachedCompactWidthKey &&
                   scaleKey == _cachedCompactScaleKey &&
                   opacityKey == _cachedCompactOpacityKey &&
                   After333Localization.CurrentLanguage == _cachedCompactLanguage &&
                   IsExpanded == _cachedCompactExpanded &&
                   string.Equals(rawLog, _cachedCompactRawLog, System.StringComparison.Ordinal);
        }

        private void RecordCompactRenderCache(int widthKey, int scaleKey, int opacityKey)
        {
            var entries = _battleBootstrapper != null ? _battleBootstrapper.CombatLogEntries : null;
            _cachedCompactEntryCount = entries != null ? entries.Count : 0;
            var lastEntry = _cachedCompactEntryCount > 0 ? entries[_cachedCompactEntryCount - 1] : null;
            _cachedCompactLastEntrySeq = lastEntry != null ? lastEntry.Sequence : -1L;
            _cachedCompactRawLog = _lastRawLog;
            _cachedCompactCollapsedVersion = _collapsedTurnVersion;
            _cachedCompactWidthKey = widthKey;
            _cachedCompactScaleKey = scaleKey;
            _cachedCompactOpacityKey = opacityKey;
            _cachedCompactLanguage = After333Localization.CurrentLanguage;
            _cachedCompactExpanded = IsExpanded;
            _compactRenderCacheValid = true;
        }

        private void RenderCompactCardRows()
        {
            if (_battleBootstrapper == null || _scrollRect == null)
            {
                return;
            }

            CompactRowRebuildCount++;
            var rows = _compactRowBuilder.BuildRows(
                _battleBootstrapper.CombatLogEntries,
                _battleBootstrapper.CombatLogLines,
                _battleBootstrapper.ResolveCombatLogCardName,
                _battleBootstrapper.IsPowerUpkeepCard,
                _collapsedTurnKeys);

            if (rows.Count == 0)
            {
                DeactivateCompactCardRows();
                return;
            }

            EnsureRowContainer();
            if (_rowContainer == null)
            {
                return;
            }

            EnsureOverlayControls();
            SetLegacyTextVisible(false);
            var wasCompact = _showingCompactRows;
            _showingCompactRows = true;
            _rowContainer.gameObject.SetActive(true);
            if (_scrollRect.content != _rowContainer) _scrollRect.content = _rowContainer;

            var viewportRect = _scrollRect.viewport != null ? _scrollRect.viewport : (RectTransform)_scrollRect.transform;
            var canScrollBefore = _lastCompactContentHeight > viewportRect.rect.height + 2f;
            var followBottom = !wasCompact || _lastRowKeys.Count == 0 || !canScrollBefore || _scrollRect.verticalNormalizedPosition <= ScrolledUpThreshold;
            var previousTopOffset = !followBottom ? _rowContainer.anchoredPosition.y : 0f;
            var removedHeight = followBottom ? 0f : MeasureTrimmedCompactHeight(rows);

            var font = _text != null ? _text.font : ResolveRuntimeKoreanFontAsset();
            var width = ComputeCompactRowWidth();
            var textScale = After333CombatLogSettings.TextScale;
            var opacityScale = After333CombatLogSettings.BackgroundOpacityScale;
            var widthKey = Mathf.RoundToInt(width);
            var scaleKey = Mathf.RoundToInt(textScale * 100f);
            var opacityKey = Mathf.RoundToInt(opacityScale * 100f);
            RecordCompactRenderCache(widthKey, scaleKey, opacityKey);
            var y = CompactRowTopPadding;
            var newNormalRowCount = 0;
            var allowHighlights = _hasInitialCompactRender && wasCompact;
            _lastRowKeys.Clear();
            _lastRowHeights.Clear();

            // Reuse existing active rows by StableKey so trimming row 0 on a 99-row log does not shift
            // every pooled slot and trigger 99 full TMP/LayoutRebuilder rebinds per append.
            _activeRowsByStableKey.Clear();
            _orderedRowWorkList.Clear();
            _unclaimedRowWorkList.Clear();

            for (var i = 0; i < _rowPool.Count; i++)
            {
                var pooled = _rowPool[i];
                if (pooled == null) continue;
                var stableKey = pooled.gameObject.activeSelf ? pooled.BoundStableKey : string.Empty;
                if (!string.IsNullOrEmpty(stableKey) && !_activeRowsByStableKey.ContainsKey(stableKey))
                {
                    _activeRowsByStableKey.Add(stableKey, pooled);
                }
                else
                {
                    _unclaimedRowWorkList.Add(pooled);
                }
            }

            for (var i = 0; i < rows.Count; i++)
            {
                var stableKey = rows[i].StableKey;
                if (!string.IsNullOrEmpty(stableKey) && _activeRowsByStableKey.TryGetValue(stableKey, out var existing))
                {
                    _activeRowsByStableKey.Remove(stableKey);
                    _orderedRowWorkList.Add(existing);
                }
                else
                {
                    _orderedRowWorkList.Add(null);
                }
            }

            if (_activeRowsByStableKey.Count > 0)
            {
                foreach (var leftover in _activeRowsByStableKey.Values)
                {
                    _unclaimedRowWorkList.Add(leftover);
                }
                _activeRowsByStableKey.Clear();
            }

            var unclaimedCursor = 0;
            for (var i = 0; i < rows.Count; i++)
            {
                var item = _orderedRowWorkList[i];
                if (item == null)
                {
                    if (unclaimedCursor < _unclaimedRowWorkList.Count)
                    {
                        item = _unclaimedRowWorkList[unclaimedCursor++];
                    }
                    else
                    {
                        item = CombatLogRowItemView.Create(_rowContainer, font, _rowContainer.gameObject.layer);
                    }
                    _orderedRowWorkList[i] = item;
                }

                var model = rows[i];
                var wasInactive = !item.gameObject.activeSelf;
                if (wasInactive) item.gameObject.SetActive(true);

                var visualKey = new CombatLogRowVisualKey(model, widthKey, scaleKey, opacityKey);
                if (!wasInactive && item.MatchesVisualKey(in visualKey))
                {
                    item.UpdateDynamicBindings(
                        model.SourceIndex,
                        model.CustomHoldPreviewEntry,
                        model.LocateRuntimeIds,
                        _battleBootstrapper,
                        _holdTarget,
                        ToggleTurnCollapsed,
                        HandleRowTapped,
                        model.TurnGroupKey);
                }
                else
                {
                    item.Bind(model, font, _battleBootstrapper, _holdTarget, width, textScale,
                        ToggleTurnCollapsed, HandleRowTapped, null, opacityScale);
                    item.SetVisualKey(in visualKey);
                }

                var itemRect = (RectTransform)item.transform;
                if (itemRect.GetSiblingIndex() != i)
                {
                    itemRect.SetSiblingIndex(i);
                }

                var targetAnchorMin = new Vector2(0f, 1f);
                var targetAnchorMax = new Vector2(1f, 1f);
                var targetPivot = new Vector2(.5f, 1f);
                var targetPos = new Vector2(0f, -y);
                var targetSize = new Vector2(0f, item.RowHeight);
                if (itemRect.anchorMin != targetAnchorMin) itemRect.anchorMin = targetAnchorMin;
                if (itemRect.anchorMax != targetAnchorMax) itemRect.anchorMax = targetAnchorMax;
                if (itemRect.pivot != targetPivot) itemRect.pivot = targetPivot;
                if (itemRect.anchoredPosition != targetPos) itemRect.anchoredPosition = targetPos;
                if (itemRect.sizeDelta != targetSize) itemRect.sizeDelta = targetSize;

                var isNewRow = !string.IsNullOrEmpty(model.StableKey) && _seenRowKeys.Add(model.StableKey);
                if (allowHighlights && isNewRow && model.Kind == CombatLogRowKind.Normal)
                {
                    item.PlayNewEntryHighlight();
                    newNormalRowCount++;
                }

                var step = item.RowHeight + CompactRowSpacing;
                _lastRowKeys.Add(model.StableKey);
                _lastRowHeights.Add(step);
                y += step;
            }

            _hasInitialCompactRender = true;
            _rowPool.Clear();
            for (var i = 0; i < _orderedRowWorkList.Count; i++)
            {
                _rowPool.Add(_orderedRowWorkList[i]);
            }

            for (var i = unclaimedCursor; i < _unclaimedRowWorkList.Count; i++)
            {
                var unused = _unclaimedRowWorkList[i];
                if (unused == null) continue;
                unused.ResetBindSignature();
                if (unused.gameObject.activeSelf) unused.gameObject.SetActive(false);
                _rowPool.Add(unused);
            }
            _orderedRowWorkList.Clear();
            _unclaimedRowWorkList.Clear();

            var totalHeight = y + Mathf.Min(_contentBottomPadding, CompactRowTopPadding);
            _lastCompactContentHeight = totalHeight;
            var contentHeight = Mathf.Max(viewportRect.rect.height, totalHeight);
            _rowContainer.sizeDelta = new Vector2(width, contentHeight);

            SyncOverlayControlPositions();
            ApplyHiddenVisibilityState();

            if (EffectiveIsHidden)
            {
                return;
            }

            if (followBottom)
            {
                _unreadRowsWhileScrolledUp = 0;
                if (_holdTarget == null || !_holdTarget.IsHolding)
                {
                    if (UnityEngine.Application.isPlaying) QueueScrollToBottom();
                    else SnapCompactRowsToBottom(viewportRect);
                }

                RefreshJumpToLatestButton();
                return;
            }

            _unreadRowsWhileScrolledUp += newNormalRowCount;
            var pos = _rowContainer.anchoredPosition;
            pos.y = Mathf.Clamp(previousTopOffset - removedHeight, 0f, Mathf.Max(0f, contentHeight - viewportRect.rect.height));
            _rowContainer.anchoredPosition = pos;
            RefreshJumpToLatestButton();
        }

        public void ToggleTurnCollapsed(string turnGroupKey)
        {
            if (string.IsNullOrEmpty(turnGroupKey)) return;
            if (!_collapsedTurnKeys.Add(turnGroupKey))
            {
                _collapsedTurnKeys.Remove(turnGroupKey);
            }

            _collapsedTurnVersion++;
            _compactRenderCacheValid = false;
            if (_showingCompactRows && _battleBootstrapper != null)
            {
                RenderCompactCardRows();
            }
        }

        public void ToggleLogHidden() => SetLogHidden(!After333CombatLogSettings.IsHidden);

        public void SetLogHidden(bool hidden)
        {
            After333CombatLogSettings.SetHidden(hidden);
        }

        private void ApplyHiddenVisibilityState()
        {
            var hidden = EffectiveIsHidden;
            if (_scrollRect != null)
            {
                _scrollRect.gameObject.SetActive(!hidden);
            }

            if (_frameBackdrop != null) _frameBackdrop.gameObject.SetActive(_showingCompactRows && !hidden);
            if (_frameBorder != null) _frameBorder.gameObject.SetActive(_showingCompactRows && !hidden);

            if (hidden)
            {
                if (_holdTarget != null) _holdTarget.CancelHold();
                if (_jumpToLatestButton != null) _jumpToLatestButton.gameObject.SetActive(false);
                if (_topScrollFade != null) _topScrollFade.gameObject.SetActive(false);
                if (_bottomScrollFade != null) _bottomScrollFade.gameObject.SetActive(false);
                if (_miniScrollbarThumb != null) _miniScrollbarThumb.gameObject.SetActive(false);
            }
        }

        private void HandleRowTapped(IReadOnlyList<string> runtimeIds)
        {
            if (_battleBootstrapper == null || runtimeIds == null || runtimeIds.Count == 0) return;
            _battleBootstrapper.HighlightCombatLogOccupants(runtimeIds);
        }

        private void DeactivateCompactCardRows()
        {
            if (_rowContainer != null) _rowContainer.gameObject.SetActive(false);
            if (_scrollRect != null && _text != null && _scrollRect.content == _rowContainer)
                _scrollRect.content = _text.rectTransform;
            SetLegacyTextVisible(true);
            SetOverlayButtonsVisible(false);
            _showingCompactRows = false;
            _compactRenderCacheValid = false;
            _hasInitialCompactRender = false;
            _unreadRowsWhileScrolledUp = 0;
            _lastRowKeys.Clear();
            _lastRowHeights.Clear();
            _seenRowKeys.Clear();
            _collapsedTurnKeys.Clear();
            _compactRowBuilder.Clear();
        }

        private void EnsureRowContainer()
        {
            if (_rowContainer != null || _scrollRect == null) return;
            var viewport = _scrollRect.viewport != null ? _scrollRect.viewport : (RectTransform)_scrollRect.transform;
            var go = new GameObject("CombatLogRowContainer", typeof(RectTransform));
            go.layer = viewport.gameObject.layer;
            _rowContainer = (RectTransform)go.transform;
            _rowContainer.SetParent(viewport, false);
            _rowContainer.anchorMin = new Vector2(0f, 1f);
            _rowContainer.anchorMax = new Vector2(0f, 1f);
            _rowContainer.pivot = new Vector2(0f, 1f);
            _rowContainer.anchoredPosition = Vector2.zero;
            _rowContainer.sizeDelta = new Vector2(ComputeCompactRowWidth(), Mathf.Max(1f, viewport.rect.height));
        }

        private void SetLegacyTextVisible(bool visible)
        {
            if (_text == null) return;
            if (_legacyTextCanvasGroup == null)
            {
                _legacyTextCanvasGroup = _text.GetComponent<CanvasGroup>();
                if (_legacyTextCanvasGroup == null) _legacyTextCanvasGroup = _text.gameObject.AddComponent<CanvasGroup>();
            }
            _legacyTextCanvasGroup.alpha = visible ? 1f : 0f;
            _legacyTextCanvasGroup.interactable = visible;
            _legacyTextCanvasGroup.blocksRaycasts = visible;
        }

        private float MeasureTrimmedCompactHeight(IReadOnlyList<CombatLogCompactRowModel> newRows)
        {
            if (_lastRowKeys.Count == 0 || newRows == null || newRows.Count == 0) return 0f;
            var removed = -1;
            for (var start = 0; start < _lastRowKeys.Count; start++)
            {
                var overlap = _lastRowKeys.Count - start;
                if (overlap > newRows.Count) continue;
                var matches = true;
                for (var i = 0; i < overlap && matches; i++)
                    matches = _lastRowKeys[start + i] == newRows[i].StableKey;
                if (matches) { removed = start; break; }
            }

            if (removed <= 0) return 0f;
            var sum = 0f;
            for (var i = 0; i < removed && i < _lastRowHeights.Count; i++) sum += _lastRowHeights[i];
            return sum;
        }

        private float ComputeCompactRowWidth()
        {
            if (_scrollRect == null) return 440f;
            var viewport = _scrollRect.viewport != null ? _scrollRect.viewport : (RectTransform)_scrollRect.transform;
            var width = viewport.rect.width > 1f ? viewport.rect.width : viewport.sizeDelta.x;
            var parentRect = viewport.parent as RectTransform;
            if (parentRect != null && parentRect.rect.width > 1f)
            {
                var remaining = parentRect.rect.xMax - viewport.anchoredPosition.x - ScreenRightMargin;
                if (remaining >= MinCompactRowWidth) width = Mathf.Min(width, remaining);
            }

            return Mathf.Clamp(width, MinCompactRowWidth, MaxCompactRowWidth);
        }

        private void SnapCompactRowsToBottom(RectTransform viewportRect)
        {
            if (_rowContainer == null || _scrollRect == null || viewportRect == null) return;
            var contentHeight = Mathf.Max(viewportRect.rect.height, _lastCompactContentHeight);
            _rowContainer.sizeDelta = new Vector2(ComputeCompactRowWidth(), contentHeight);
            _scrollRect.StopMovement();
            _scrollRect.verticalNormalizedPosition = 0f;
            _unreadRowsWhileScrolledUp = 0;
            RefreshJumpToLatestButton();
        }

        private void ApplyExpandedHeightFromSettings(
            RectTransform targetRect,
            RectTransform parentRect,
            float topOffsetFromTop)
        {
            if (_collapsedViewportHeight <= 1f && targetRect.sizeDelta.y > 1f)
                _collapsedViewportHeight = targetRect.sizeDelta.y;

            var baseHeight = _collapsedViewportHeight > 1f ? _collapsedViewportHeight : Mathf.Max(140f, targetRect.sizeDelta.y);
            var targetHeight = baseHeight;
            if (EffectiveIsExpanded)
            {
                var desiredHeight = Mathf.Max(baseHeight * ExpandHeightMultiplier, baseHeight + ExpandMinHeightBoost);
                if (parentRect != null && parentRect.rect.height > 1f)
                {
                    var maxAvailable = parentRect.rect.height - topOffsetFromTop - ExpandBottomHandSafeMargin;
                    if (maxAvailable > baseHeight) desiredHeight = Mathf.Min(desiredHeight, maxAvailable);
                }

                targetHeight = desiredHeight;
            }

            targetRect.sizeDelta = new Vector2(targetRect.sizeDelta.x, targetHeight);
        }

        public bool TryGetRightEdgeWorldPosition(out Vector3 rightEdgeWorldPosition)
        {
            rightEdgeWorldPosition = default;
            var targetRect = _scrollRect != null
                ? (_scrollRect.viewport != null ? _scrollRect.viewport : (RectTransform)_scrollRect.transform)
                : (_text != null ? _text.rectTransform : null);
            if (targetRect == null || !targetRect.gameObject.activeInHierarchy)
            {
                return false;
            }

            var visibleWidth = Mathf.Min(
                targetRect.rect.width > 1f ? targetRect.rect.width : targetRect.sizeDelta.x,
                ComputeCompactRowWidth());
            if (visibleWidth <= 1f)
            {
                return false;
            }

            var rectLeft = targetRect.rect.width > 1f
                ? targetRect.rect.xMin
                : -targetRect.pivot.x * targetRect.sizeDelta.x;
            var localRightX = rectLeft + visibleWidth;
            rightEdgeWorldPosition = targetRect.TransformPoint(new Vector3(localRightX, 0f, 0f));
            return true;
        }

        public void JumpToLatest()
        {
            _unreadRowsWhileScrolledUp = 0;
            if (_scrollRect == null) return;
            var viewportRect = _scrollRect.viewport != null ? _scrollRect.viewport : (RectTransform)_scrollRect.transform;
            if (_showingCompactRows && _rowContainer != null)
            {
                if (UnityEngine.Application.isPlaying) QueueScrollToBottom();
                else SnapCompactRowsToBottom(viewportRect);
            }
            else
            {
                _scrollRect.StopMovement();
                _scrollRect.verticalNormalizedPosition = 0f;
            }

            RefreshJumpToLatestButton();
        }

        private void EnsureOverlayControls()
        {
            if (_scrollRect == null) return;
            var viewport = _scrollRect.viewport != null ? _scrollRect.viewport : (RectTransform)_scrollRect.transform;
            var overlayParent = viewport.parent as RectTransform;
            if (overlayParent == null) return;

            BindScrollListener();
            var font = _text != null ? _text.font : ResolveRuntimeKoreanFontAsset();
            var layer = viewport.gameObject.layer;

            if (_frameBackdrop == null)
            {
                var frameBgGo = new GameObject("CombatLogFrameBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                frameBgGo.layer = layer;
                _frameBackdropRect = (RectTransform)frameBgGo.transform;
                _frameBackdropRect.SetParent(overlayParent, false);
                _frameBackdrop = frameBgGo.GetComponent<Image>();
                OwnedCardRoundedSprites.ApplySliced(_frameBackdrop, CombatLogPixels.Panel);
                _frameBackdrop.color = FrameBackdropColor;
                _frameBackdrop.raycastTarget = false;
                frameBgGo.SetActive(false);
            }

            if (_frameBorder == null)
            {
                var frameBorderGo = new GameObject("CombatLogFrameBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                frameBorderGo.layer = layer;
                _frameBorderRect = (RectTransform)frameBorderGo.transform;
                _frameBorderRect.SetParent(overlayParent, false);
                _frameBorder = frameBorderGo.GetComponent<Image>();
                OwnedCardRoundedSprites.ApplySliced(_frameBorder, CombatLogPixels.Border);
                _frameBorder.color = FrameBorderColor;
                _frameBorder.raycastTarget = false;
                frameBorderGo.SetActive(false);
            }

            if (_topScrollFade == null)
            {
                var topGo = new GameObject("CombatLogTopScrollFade", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                topGo.layer = layer;
                _topScrollFadeRect = (RectTransform)topGo.transform;
                _topScrollFadeRect.SetParent(overlayParent, false);
                _topScrollFade = topGo.GetComponent<Image>();
                _topScrollFade.sprite = OwnedCardRoundedSprites.BottomFadeGradient();
                _topScrollFade.color = ScrollFadeColor;
                _topScrollFade.raycastTarget = false;
                _topScrollFadeRect.localScale = new Vector3(1f, -1f, 1f); // Flip vertically so opaque edge sits at top
                topGo.SetActive(false);
            }

            if (_bottomScrollFade == null)
            {
                var bottomGo = new GameObject("CombatLogBottomScrollFade", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                bottomGo.layer = layer;
                _bottomScrollFadeRect = (RectTransform)bottomGo.transform;
                _bottomScrollFadeRect.SetParent(overlayParent, false);
                _bottomScrollFade = bottomGo.GetComponent<Image>();
                _bottomScrollFade.sprite = OwnedCardRoundedSprites.BottomFadeGradient();
                _bottomScrollFade.color = ScrollFadeColor;
                _bottomScrollFade.raycastTarget = false;
                bottomGo.SetActive(false);
            }

            if (_miniScrollbarThumb == null)
            {
                var barGo = new GameObject("CombatLogMiniScrollbar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                barGo.layer = layer;
                _miniScrollbarThumbRect = (RectTransform)barGo.transform;
                _miniScrollbarThumbRect.SetParent(overlayParent, false);
                _miniScrollbarThumb = barGo.GetComponent<Image>();
                _miniScrollbarThumb.color = MiniScrollbarThumbColor;
                _miniScrollbarThumb.raycastTarget = false;
                barGo.SetActive(false);
            }

            if (_jumpToLatestButton == null)
            {
                _jumpToLatestButton = CreateJumpToLatestButton(
                    "CombatLogJumpToLatestButton", overlayParent, font, layer);
                _jumpToLatestButton.onClick.AddListener(JumpToLatest);
                _jumpToLatestButton.gameObject.SetActive(false);
            }

            if (font != null && _jumpToLatestLabel != null && _jumpToLatestLabel.font != font)
            {
                _jumpToLatestLabel.font = font;
            }
        }

        private void SyncOverlayControlPositions()
        {
            if (_scrollRect == null) return;
            var viewport = _scrollRect.viewport != null ? _scrollRect.viewport : (RectTransform)_scrollRect.transform;
            if (viewport == null) return;

            var viewportWidth = ComputeCompactRowWidth();
            var viewportHeight = viewport.rect.height > 1f ? viewport.rect.height : viewport.sizeDelta.y;
            var leftX = viewport.anchoredPosition.x - viewport.pivot.x * viewportWidth;
            var topRightX = leftX + viewportWidth;
            var topY = viewport.anchoredPosition.y + (1f - viewport.pivot.y) * viewportHeight;
            var bottomY = topY - viewportHeight;
            var opacityScale = After333CombatLogSettings.BackgroundOpacityScale;

            if (_frameBackdropRect != null)
            {
                _frameBackdropRect.anchorMin = viewport.anchorMin;
                _frameBackdropRect.anchorMax = viewport.anchorMax;
                _frameBackdropRect.pivot = new Vector2(0f, 1f);
                _frameBackdropRect.anchoredPosition = new Vector2(leftX - OuterFramePadding, topY + OuterFramePadding);
                _frameBackdropRect.sizeDelta = new Vector2(viewportWidth + OuterFramePadding * 2f, viewportHeight + OuterFramePadding * 2f);
                var scrollIdx = _scrollRect.transform.GetSiblingIndex();
                if (_frameBackdropRect.GetSiblingIndex() > scrollIdx)
                {
                    _frameBackdropRect.SetSiblingIndex(scrollIdx);
                }

                _frameBackdrop.color = new Color(
                    FrameBackdropColor.r,
                    FrameBackdropColor.g,
                    FrameBackdropColor.b,
                    Mathf.Clamp(FrameBackdropColor.a * opacityScale, 0.14f, 0.98f));
            }

            if (_frameBorderRect != null)
            {
                _frameBorderRect.anchorMin = viewport.anchorMin;
                _frameBorderRect.anchorMax = viewport.anchorMax;
                _frameBorderRect.pivot = new Vector2(0f, 1f);
                _frameBorderRect.anchoredPosition = new Vector2(leftX - OuterFramePadding, topY + OuterFramePadding);
                _frameBorderRect.sizeDelta = new Vector2(viewportWidth + OuterFramePadding * 2f, viewportHeight + OuterFramePadding * 2f);
                _frameBorderRect.SetAsLastSibling();
            }

            if (_topScrollFadeRect != null)
            {
                _topScrollFadeRect.anchorMin = viewport.anchorMin;
                _topScrollFadeRect.anchorMax = viewport.anchorMax;
                _topScrollFadeRect.pivot = new Vector2(0f, 0f); // flipped localScale.y=-1 draws downward from topY
                _topScrollFadeRect.anchoredPosition = new Vector2(leftX, topY);
                _topScrollFadeRect.sizeDelta = new Vector2(viewportWidth, ScrollFadeHeight);
                _topScrollFadeRect.SetAsLastSibling();
            }

            if (_bottomScrollFadeRect != null)
            {
                _bottomScrollFadeRect.anchorMin = viewport.anchorMin;
                _bottomScrollFadeRect.anchorMax = viewport.anchorMax;
                _bottomScrollFadeRect.pivot = new Vector2(0f, 0f);
                _bottomScrollFadeRect.anchoredPosition = new Vector2(leftX, bottomY);
                _bottomScrollFadeRect.sizeDelta = new Vector2(viewportWidth, ScrollFadeHeight);
                _bottomScrollFadeRect.SetAsLastSibling();
            }

            if (_miniScrollbarThumbRect != null)
            {
                _miniScrollbarThumbRect.anchorMin = viewport.anchorMin;
                _miniScrollbarThumbRect.anchorMax = viewport.anchorMax;
                _miniScrollbarThumbRect.pivot = new Vector2(1f, 1f);
                _miniScrollbarThumbRect.SetAsLastSibling();
            }

            if (_jumpToLatestRect != null)
            {
                _jumpToLatestRect.anchorMin = viewport.anchorMin;
                _jumpToLatestRect.anchorMax = viewport.anchorMax;
                _jumpToLatestRect.pivot = new Vector2(1f, 0f);
                _jumpToLatestRect.anchoredPosition = new Vector2(topRightX - 4f, bottomY + 4f);
                _jumpToLatestRect.SetAsLastSibling();
            }
        }

        private void RefreshJumpToLatestButton()
        {
            if (_jumpToLatestButton == null || _scrollRect == null) return;
            var viewportRect = _scrollRect.viewport != null ? _scrollRect.viewport : (RectTransform)_scrollRect.transform;
            var contentHeight = _showingCompactRows && _rowContainer != null
                ? _rowContainer.sizeDelta.y
                : (_scrollRect.content != null ? _scrollRect.content.rect.height : 0f);
            var canScroll = _showingCompactRows && contentHeight > viewportRect.rect.height + 6f;
            var normPos = Mathf.Clamp01(_scrollRect.verticalNormalizedPosition);
            var isScrolledUp = canScroll && normPos > ScrolledUpThreshold;
            if (!isScrolledUp) _unreadRowsWhileScrolledUp = 0;

            RefreshScrollEdgeIndicators(viewportRect, contentHeight, canScroll, normPos, revealMiniScrollbar: false);

            _jumpToLatestButton.gameObject.SetActive(isScrolledUp);
            if (isScrolledUp && _jumpToLatestLabel != null)
            {
                var hasUnread = _unreadRowsWhileScrolledUp > 0;
                _jumpToLatestLabel.text = hasUnread
                    ? After333Localization.Tf("battle.log_new_rows", _unreadRowsWhileScrolledUp)
                    : After333Localization.T("battle.log_latest");
                if (_jumpToLatestRect != null)
                {
                    _jumpToLatestRect.sizeDelta = hasUnread ? new Vector2(86f, 26f) : new Vector2(72f, 26f);
                }

                if (_jumpToLatestBg != null) _jumpToLatestBg.color = hasUnread ? JumpButtonUnreadBgColor : JumpButtonBgColor;
                if (_jumpToLatestBorder != null) _jumpToLatestBorder.color = hasUnread ? JumpButtonUnreadBorderColor : JumpButtonBorderColor;
                if (_jumpToLatestGlow != null) _jumpToLatestGlow.color = hasUnread ? JumpButtonUnreadGlowColor : JumpButtonGlowColor;
                if (_jumpToLatestSheen != null) _jumpToLatestSheen.color = hasUnread ? JumpButtonUnreadSheenColor : JumpButtonSheenColor;
                if (_jumpToLatestArrow != null) _jumpToLatestArrow.color = hasUnread ? JumpButtonUnreadArrowColor : JumpButtonArrowColor;
                if (_jumpToLatestArrowRect != null) _jumpToLatestArrowRect.anchoredPosition = new Vector2(0f, JumpButtonArrowBaseY);
                SyncOverlayControlPositions();
            }
        }

        private void RefreshScrollEdgeIndicators(
            RectTransform viewportRect,
            float contentHeight,
            bool canScroll,
            float normPos,
            bool revealMiniScrollbar)
        {
            if (_topScrollFade != null)
            {
                _topScrollFade.gameObject.SetActive(canScroll && normPos < 0.985f);
            }

            if (_bottomScrollFade != null)
            {
                _bottomScrollFade.gameObject.SetActive(canScroll && normPos > 0.015f);
            }

            if (_miniScrollbarThumb == null || _miniScrollbarThumbRect == null) return;
            if (!canScroll)
            {
                _miniScrollbarThumb.gameObject.SetActive(false);
                return;
            }

            var viewportWidth = ComputeCompactRowWidth();
            var viewportHeight = viewportRect.rect.height > 1f ? viewportRect.rect.height : viewportRect.sizeDelta.y;
            var leftX = viewportRect.anchoredPosition.x - viewportRect.pivot.x * viewportWidth;
            var topRightX = leftX + viewportWidth;
            var topY = viewportRect.anchoredPosition.y + (1f - viewportRect.pivot.y) * viewportHeight;

            var trackHeight = Mathf.Max(24f, viewportHeight - 8f);
            var thumbHeight = Mathf.Clamp(trackHeight * (viewportHeight / Mathf.Max(viewportHeight, contentHeight)), 20f, trackHeight);
            var travel = Mathf.Max(0f, trackHeight - thumbHeight);
            // normPos == 1 is top, normPos == 0 is bottom
            var offsetFromTop = (1f - normPos) * travel;
            _miniScrollbarThumbRect.anchoredPosition = new Vector2(topRightX - 2f, topY - 4f - offsetFromTop);
            _miniScrollbarThumbRect.sizeDelta = new Vector2(MiniScrollbarWidth, thumbHeight);

            if (revealMiniScrollbar)
            {
                _miniScrollbarVisibleUntil = Time.unscaledTime + MiniScrollbarFadeHoldSeconds;
                _miniScrollbarThumb.color = MiniScrollbarThumbColor;
                _miniScrollbarThumb.gameObject.SetActive(true);
            }
        }

        private void SetOverlayButtonsVisible(bool visible)
        {
            if (!visible)
            {
                if (_jumpToLatestButton != null) _jumpToLatestButton.gameObject.SetActive(false);
                if (_topScrollFade != null) _topScrollFade.gameObject.SetActive(false);
                if (_bottomScrollFade != null) _bottomScrollFade.gameObject.SetActive(false);
                if (_miniScrollbarThumb != null) _miniScrollbarThumb.gameObject.SetActive(false);
                if (_frameBackdrop != null) _frameBackdrop.gameObject.SetActive(false);
                if (_frameBorder != null) _frameBorder.gameObject.SetActive(false);
            }
        }

        private void BindScrollListener()
        {
            if (_scrollListenerBound || _scrollRect == null) return;
            _scrollRect.onValueChanged.AddListener(OnScrollRectValueChanged);
            _scrollListenerBound = true;
        }

        private void UnbindScrollListener()
        {
            if (!_scrollListenerBound || _scrollRect == null) return;
            _scrollRect.onValueChanged.RemoveListener(OnScrollRectValueChanged);
            _scrollListenerBound = false;
        }

        private void OnScrollRectValueChanged(Vector2 _)
        {
            if (!_showingCompactRows) return;
            RefreshJumpToLatestButton();
            if (_scrollRect != null)
            {
                var viewportRect = _scrollRect.viewport != null ? _scrollRect.viewport : (RectTransform)_scrollRect.transform;
                var contentHeight = _rowContainer != null ? _rowContainer.sizeDelta.y : 0f;
                var canScroll = contentHeight > viewportRect.rect.height + 6f;
                RefreshScrollEdgeIndicators(viewportRect, contentHeight, canScroll, Mathf.Clamp01(_scrollRect.verticalNormalizedPosition), revealMiniScrollbar: true);
            }
        }

        private Button CreateJumpToLatestButton(
            string name,
            RectTransform parent,
            TMP_FontAsset font,
            int layer)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.layer = layer;
            _jumpToLatestRect = (RectTransform)go.transform;
            _jumpToLatestRect.SetParent(parent, false);
            _jumpToLatestRect.sizeDelta = new Vector2(72f, 26f);

            // Soft translucent drop glow behind the pill
            var glowGo = new GameObject("OuterGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            glowGo.layer = layer;
            var glowRect = (RectTransform)glowGo.transform;
            glowRect.SetParent(_jumpToLatestRect, false);
            glowRect.anchorMin = Vector2.zero;
            glowRect.anchorMax = Vector2.one;
            glowRect.offsetMin = new Vector2(-4f, -4f);
            glowRect.offsetMax = new Vector2(4f, 4f);
            _jumpToLatestGlow = glowGo.GetComponent<Image>();
            OwnedCardRoundedSprites.ApplySliced(_jumpToLatestGlow, OwnedCardRoundedSprites.OuterGlow(9, 4));
            _jumpToLatestGlow.color = JumpButtonGlowColor;
            _jumpToLatestGlow.raycastTarget = false;

            // Translucent rounded pill body
            _jumpToLatestBg = go.GetComponent<Image>();
            OwnedCardRoundedSprites.ApplySliced(_jumpToLatestBg, OwnedCardRoundedSprites.Filled(9));
            _jumpToLatestBg.color = JumpButtonBgColor;
            _jumpToLatestBg.raycastTarget = true;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = _jumpToLatestBg;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.15f, 1f);
            colors.pressedColor = new Color(.84f, .90f, .98f, .92f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = .08f;
            btn.colors = colors;

            // Subtle upper glass sheen strip
            var sheenGo = new GameObject("TopSheen", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            sheenGo.layer = layer;
            var sheenRect = (RectTransform)sheenGo.transform;
            sheenRect.SetParent(_jumpToLatestRect, false);
            sheenRect.anchorMin = new Vector2(0f, .52f);
            sheenRect.anchorMax = new Vector2(1f, 1f);
            sheenRect.offsetMin = new Vector2(1.5f, 0f);
            sheenRect.offsetMax = new Vector2(-1.5f, -1f);
            _jumpToLatestSheen = sheenGo.GetComponent<Image>();
            OwnedCardRoundedSprites.ApplySliced(_jumpToLatestSheen, OwnedCardRoundedSprites.Filled(8));
            _jumpToLatestSheen.color = JumpButtonSheenColor;
            _jumpToLatestSheen.raycastTarget = false;

            // Luminous translucent outline ring
            var borderGo = new GameObject("BorderRing", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            borderGo.layer = layer;
            var borderRect = (RectTransform)borderGo.transform;
            borderRect.SetParent(_jumpToLatestRect, false);
            borderRect.anchorMin = Vector2.zero;
            borderRect.anchorMax = Vector2.one;
            borderRect.offsetMin = Vector2.zero;
            borderRect.offsetMax = Vector2.zero;
            _jumpToLatestBorder = borderGo.GetComponent<Image>();
            OwnedCardRoundedSprites.ApplySliced(_jumpToLatestBorder, OwnedCardRoundedSprites.Ring(9, 1));
            _jumpToLatestBorder.color = JumpButtonBorderColor;
            _jumpToLatestBorder.raycastTarget = false;

            // Label positioned in the upper tier above the downward chevron
            var textGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textGo.layer = layer;
            var textRect = (RectTransform)textGo.transform;
            textRect.SetParent(_jumpToLatestRect, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(5f, 9f);
            textRect.offsetMax = new Vector2(-5f, -1f);

            _jumpToLatestLabel = textGo.GetComponent<TMP_Text>();
            if (font != null) _jumpToLatestLabel.font = font;
            _jumpToLatestLabel.fontSize = 10.5f;
            _jumpToLatestLabel.fontStyle = FontStyles.Bold;
            _jumpToLatestLabel.alignment = TextAlignmentOptions.Midline;
            _jumpToLatestLabel.color = new Color(.92f, .97f, 1f, .94f);
            _jumpToLatestLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _jumpToLatestLabel.raycastTarget = false;

            // Downward '>' chevron arrow directly below the label
            var arrowGo = new GameObject("DownArrow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            arrowGo.layer = layer;
            _jumpToLatestArrowRect = (RectTransform)arrowGo.transform;
            _jumpToLatestArrowRect.SetParent(_jumpToLatestRect, false);
            _jumpToLatestArrowRect.anchorMin = new Vector2(.5f, 0f);
            _jumpToLatestArrowRect.anchorMax = new Vector2(.5f, 0f);
            _jumpToLatestArrowRect.pivot = new Vector2(.5f, 0f);
            _jumpToLatestArrowRect.anchoredPosition = new Vector2(0f, JumpButtonArrowBaseY);
            _jumpToLatestArrowRect.sizeDelta = new Vector2(11f, 6f);
            _jumpToLatestArrow = arrowGo.GetComponent<Image>();
            _jumpToLatestArrow.sprite = OwnedCardRoundedSprites.DownChevron();
            _jumpToLatestArrow.preserveAspect = true;
            _jumpToLatestArrow.color = JumpButtonArrowColor;
            _jumpToLatestArrow.raycastTarget = false;

            return btn;
        }

        // Height of the leading lines that the new log dropped (the old log's tail must be the new log's head).
        public float MeasureTrimmedLeadingHeight(string previousRawLog, string newRawLog)
        {
            if (_text == null || string.IsNullOrEmpty(previousRawLog) || string.IsNullOrEmpty(newRawLog)) return 0f;
            var oldLines = previousRawLog.Split(new[] { "\r\n", "\n" }, System.StringSplitOptions.None);
            var newLines = newRawLog.Split(new[] { "\r\n", "\n" }, System.StringSplitOptions.None);
            var removed = -1;
            for (var start = 0; start < oldLines.Length; start++)
            {
                var overlap = oldLines.Length - start;
                if (overlap > newLines.Length) continue;
                var matches = true;
                for (var i = 0; i < overlap && matches; i++) matches = oldLines[start + i] == newLines[i];
                if (matches) { removed = start; break; }
            }
            if (removed <= 0) return 0f;
            var width = Mathf.Max(1f, _text.rectTransform.rect.width);
            var allHeight = _text.GetPreferredValues(
                BattleRichTextStyler.StyleCombatLog(previousRawLog, FallbackText), width, Mathf.Infinity).y;
            var keptHeight = _text.GetPreferredValues(
                BattleRichTextStyler.StyleCombatLog(string.Join("\n", oldLines, removed, oldLines.Length - removed), FallbackText),
                width, Mathf.Infinity).y;
            return Mathf.Max(0f, allHeight - keptHeight);
        }

        private void KeepReadingPosition(float targetTopOffset)
        {
            if (_scrollRect == null || _text == null) return;
            var contentRect = _scrollRect.content != null ? _scrollRect.content : _text.rectTransform;
            var viewportRect = _scrollRect.viewport != null ? _scrollRect.viewport : (RectTransform)_scrollRect.transform;
            _text.ForceMeshUpdate();
            var preferredHeight = _text.GetPreferredValues(_text.text, Mathf.Max(1f, viewportRect.rect.width), Mathf.Infinity).y +
                                  _contentBottomPadding;
            var contentHeight = Mathf.Max(viewportRect.rect.height, preferredHeight);
            contentRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);
            var position = contentRect.anchoredPosition;
            position.y = Mathf.Clamp(targetTopOffset, 0f, Mathf.Max(0f, contentHeight - viewportRect.rect.height));
            contentRect.anchoredPosition = position;
        }

        private string FormatInteractiveLog(string logText)
        {
            if (_battleBootstrapper == null || logText != _battleBootstrapper.CombatLogText)
                return BattleRichTextStyler.StyleCombatLog(logText, FallbackText);
            var lines = logText.Split(new[] { "\r\n", "\n" }, System.StringSplitOptions.None);
            var result = new System.Text.StringBuilder();
            for (var i = 0; i < lines.Length; i++)
            {
                if (i > 0) result.AppendLine();
                var styled = BattleRichTextStyler.StyleCombatLog(lines[i], FallbackText);
                if (_battleBootstrapper.TryGetCombatLogAttackPreview(i, out _))
                    result.Append("<link=\"combat-").Append(i).Append("\">").Append(styled).Append("</link>");
                else result.Append(styled);
            }
            return result.ToString();
        }

        [ContextMenu("Ensure Editable Combat Log Scroll Area")]
        private void EnsureScrollArea()
        {
            After333CombatLogSettings.Changed -= HandleCombatLogSettingsChanged;
            After333CombatLogSettings.Changed += HandleCombatLogSettingsChanged;
            BattleOutcomeBannerView.CombatLogReviewStateChanged -= HandleOutcomeReviewStateChanged;
            BattleOutcomeBannerView.CombatLogReviewStateChanged += HandleOutcomeReviewStateChanged;
            if (_text == null)
            {
                return;
            }

            if (_scrollRect == null)
            {
                _scrollRect = _text.GetComponentInParent<ScrollRect>(true);
            }

            if (_scrollRect == null)
            {
                _scrollRect = CreateScrollAreaAroundText(_text);
            }

            if (_scrollRect != null)
            {
                _scrollRect.horizontal = false;
                _scrollRect.vertical = true;
                _scrollRect.movementType = ScrollRect.MovementType.Clamped;
                _scrollRect.scrollSensitivity = 32f;
            }
        }

        public void ApplyRightOfPlayerTilesBelowOpponentHandLayout()
            => ApplyRightOfPlayerTilesBelowOpponentHandLayout(force: true);

        public void ApplyRightOfPlayerTilesBelowOpponentHandLayout(bool force)
        {
            if (_text == null)
            {
                return;
            }

            var targetRect = _scrollRect != null
                ? (_scrollRect.viewport != null ? _scrollRect.viewport : (RectTransform)_scrollRect.transform)
                : _text.rectTransform;
            if (targetRect == null)
            {
                return;
            }

            if (_boardPresenter == null)
            {
                _boardPresenter = FindFirstObjectByType<BoardPresenter>();
            }

            var parentRect = targetRect.parent as RectTransform;
            var parentSize = parentRect != null ? parentRect.rect.size : Vector2.zero;
            var screenSize = new Vector2Int(Screen.width, Screen.height);
            var rightEdgeWorld = Vector3.zero;
            var hasPlayerRight = _boardPresenter != null &&
                _boardPresenter.TryGetPlayerTilesRightEdgeWorldPosition(out rightEdgeWorld);
            var opponentLeftWorld = Vector3.zero;
            var hasOpponentLeft = _boardPresenter != null &&
                _boardPresenter.TryGetOpponentTilesLeftEdgeWorldPosition(out opponentLeftWorld);
            var isExpandedSetting = EffectiveIsExpanded;

            // User 2026-12-04 (#8): skip redundant LateUpdate RectTransform writes when nothing changed.
            if (!force && _hasLayoutSignature &&
                _lastScreenSize == screenSize &&
                (parentSize - _lastParentSize).sqrMagnitude < 0.25f &&
                hasPlayerRight == _lastHadPlayerRight &&
                (!hasPlayerRight || (rightEdgeWorld - _lastPlayerRightWorld).sqrMagnitude < 0.0001f) &&
                hasOpponentLeft == _lastHadOpponentLeft &&
                (!hasOpponentLeft || (opponentLeftWorld - _lastOpponentLeftWorld).sqrMagnitude < 0.0001f) &&
                isExpandedSetting == _lastAppliedExpanded)
            {
                return;
            }

            _hasLayoutSignature = true;
            _lastScreenSize = screenSize;
            _lastParentSize = parentSize;
            _lastHadPlayerRight = hasPlayerRight;
            _lastPlayerRightWorld = rightEdgeWorld;
            _lastHadOpponentLeft = hasOpponentLeft;
            _lastOpponentLeftWorld = opponentLeftWorld;
            _lastAppliedExpanded = isExpandedSetting;

            if (_defaultViewportWidth <= 1f && targetRect.sizeDelta.x > 1f)
            {
                _defaultViewportWidth = targetRect.sizeDelta.x;
            }

            // User 2026-12-04: dock combat log at the very top-left of the center space between player and opponent tiles
            // so the opponent hand can sit cleanly beside it on the top-right.
            var topMargin = Mathf.Max(0f, _topEdgeMargin);
            var topOffset = -topMargin;
            if (parentRect != null && hasPlayerRight)
            {
                var localRightEdge = parentRect.InverseTransformPoint(rightEdgeWorld);
                var horizontalOffsetFromCenter = localRightEdge.x + _spacingRightOfPlayerTiles;
                targetRect.anchorMin = new Vector2(0.5f, 1f);
                targetRect.anchorMax = new Vector2(0.5f, 1f);
                targetRect.pivot = new Vector2(0f, 1f);
                targetRect.anchoredPosition = new Vector2(horizontalOffsetFromCenter, topOffset);

                if (hasOpponentLeft)
                {
                    var localOpponentLeft = parentRect.InverseTransformPoint(opponentLeftWorld);
                    var centerSpan = localOpponentLeft.x - localRightEdge.x;
                    if (centerSpan > MinTopLeftCombatLogWidth)
                    {
                        var preferredMax = _defaultViewportWidth > 1f
                            ? Mathf.Min(_defaultViewportWidth, MaxCompactRowWidth)
                            : MaxCompactRowWidth;
                        var maxAllowedForLeftSlot = Mathf.Clamp(
                            (centerSpan - _spacingRightOfPlayerTiles) * TopCenterWidthShareForCombatLog,
                            MinTopLeftCombatLogWidth,
                            preferredMax);
                        targetRect.sizeDelta = new Vector2(maxAllowedForLeftSlot, targetRect.sizeDelta.y);
                    }
                }

                ApplyExpandedHeightFromSettings(targetRect, parentRect, topMargin);
                SyncCompactRowContainerWidth();
                SyncOverlayControlPositions();
                return;
            }

            targetRect.anchorMin = new Vector2(0.5f, 1f);
            targetRect.anchorMax = new Vector2(0.5f, 1f);
            targetRect.pivot = new Vector2(0.5f, 1f);
            targetRect.anchoredPosition = new Vector2(0f, topOffset);
            ApplyExpandedHeightFromSettings(targetRect, parentRect, topMargin);
            SyncCompactRowContainerWidth();
            SyncOverlayControlPositions();
        }

        private void SyncCompactRowContainerWidth()
        {
            if (!_showingCompactRows || _rowContainer == null) return;
            var targetWidth = ComputeCompactRowWidth();
            if (Mathf.Abs(_rowContainer.sizeDelta.x - targetWidth) > .5f)
            {
                _rowContainer.sizeDelta = new Vector2(targetWidth, _rowContainer.sizeDelta.y);
                if (_battleBootstrapper != null)
                {
                    RenderCompactCardRows();
                }
            }
        }

        private static ScrollRect CreateScrollAreaAroundText(TMP_Text text)
        {
            var textRect = text.rectTransform;
            var originalParent = textRect.parent;
            if (originalParent == null)
            {
                return null;
            }

            var originalSiblingIndex = textRect.GetSiblingIndex();
            var originalAnchorMin = textRect.anchorMin;
            var originalAnchorMax = textRect.anchorMax;
            var originalPivot = textRect.pivot;
            var originalAnchoredPosition = textRect.anchoredPosition;
            var originalSizeDelta = textRect.sizeDelta;
            var originalLocalRotation = textRect.localRotation;
            var originalLocalScale = textRect.localScale;

            var scrollObject = new GameObject(
                "CombatLogScrollArea",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(RectMask2D),
                typeof(ScrollRect));
            scrollObject.layer = text.gameObject.layer;

            var scrollRectTransform = (RectTransform)scrollObject.transform;
            scrollRectTransform.SetParent(originalParent, false);
            scrollRectTransform.SetSiblingIndex(originalSiblingIndex);
            scrollRectTransform.anchorMin = originalAnchorMin;
            scrollRectTransform.anchorMax = originalAnchorMax;
            scrollRectTransform.pivot = originalPivot;
            scrollRectTransform.anchoredPosition = originalAnchoredPosition;
            scrollRectTransform.sizeDelta = originalSizeDelta;
            scrollRectTransform.localRotation = originalLocalRotation;
            scrollRectTransform.localScale = originalLocalScale;

            var viewportImage = scrollObject.GetComponent<Image>();
            viewportImage.color = new Color(0f, 0f, 0f, 0f);
            viewportImage.raycastTarget = true;

            textRect.SetParent(scrollRectTransform, false);
            textRect.anchorMin = new Vector2(0f, 1f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.pivot = new Vector2(0.5f, 1f);
            textRect.anchoredPosition = Vector2.zero;
            textRect.sizeDelta = new Vector2(0f, Mathf.Max(1f, originalSizeDelta.y));
            textRect.localRotation = Quaternion.identity;
            textRect.localScale = Vector3.one;

            text.raycastTarget = false;
            text.overflowMode = TextOverflowModes.Overflow;
            text.textWrappingMode = TextWrappingModes.Normal;

            var scrollRect = scrollObject.GetComponent<ScrollRect>();
            scrollRect.content = textRect;
            scrollRect.viewport = scrollRectTransform;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.inertia = true;
            scrollRect.decelerationRate = 0.135f;
            scrollRect.scrollSensitivity = 32f;
            return scrollRect;
        }

        private void QueueScrollToBottom()
        {
            if (_scrollRect == null || !isActiveAndEnabled)
            {
                return;
            }

            if (_scrollToBottomCoroutine != null)
            {
                StopCoroutine(_scrollToBottomCoroutine);
            }

            _scrollToBottomCoroutine = StartCoroutine(ScrollToBottomAfterLayout());
        }

        private IEnumerator ScrollToBottomAfterLayout()
        {
            yield return null;

            if (_text == null || _scrollRect == null)
            {
                _scrollToBottomCoroutine = null;
                yield break;
            }

            var viewportRect = _scrollRect.viewport != null
                ? _scrollRect.viewport
                : (RectTransform)_scrollRect.transform;
            if (_showingCompactRows && _rowContainer != null)
            {
                SnapCompactRowsToBottom(viewportRect);
                Canvas.ForceUpdateCanvases();
                _scrollRect.StopMovement();
                _scrollRect.verticalNormalizedPosition = 0f;
                _scrollToBottomCoroutine = null;
                yield break;
            }

            var contentRect = _scrollRect.content != null
                ? _scrollRect.content
                : _text.rectTransform;
            var availableWidth = Mathf.Max(1f, viewportRect.rect.width);

            _text.ForceMeshUpdate();
            var preferredHeight = _text.GetPreferredValues(
                _text.text,
                availableWidth,
                Mathf.Infinity).y + _contentBottomPadding;
            contentRect.SetSizeWithCurrentAnchors(
                RectTransform.Axis.Vertical,
                Mathf.Max(viewportRect.rect.height, preferredHeight));

            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
            Canvas.ForceUpdateCanvases();
            _scrollRect.StopMovement();
            _scrollRect.verticalNormalizedPosition = 0f;
            _scrollToBottomCoroutine = null;
        }

        private void ApplyKoreanFont()
        {
            if (_text == null)
            {
                return;
            }

            var fontAsset = _koreanFontAsset != null
                ? _koreanFontAsset
                : ResolveRuntimeKoreanFontAsset();
            if (fontAsset != null && _text.font != fontAsset)
            {
                _text.font = fontAsset;
            }
        }

        internal static TMP_FontAsset ResolveRuntimeKoreanFontAsset()
        {
            if (s_runtimeKoreanFontAsset != null || s_runtimeFontResolutionAttempted)
            {
                return s_runtimeKoreanFontAsset;
            }

            s_runtimeFontResolutionAttempted = true;

            // User 2026-12-04 (#8): reuse an already-loaded static Korean TMP_FontAsset before
            // allocating a runtime dynamic OS font atlas (avoids 90pt multi-atlas GPU memory spikes).
            var sharedKoreanFont = TryFindLoadedKoreanFontAsset();
            if (sharedKoreanFont != null)
            {
                s_runtimeKoreanFontAsset = sharedKoreanFont;
                return s_runtimeKoreanFontAsset;
            }

            try
            {
                var sourceFont = Font.CreateDynamicFontFromOSFont(KoreanFontCandidates, 32);
                if (sourceFont == null)
                {
                    return null;
                }

                sourceFont.hideFlags = HideFlags.HideAndDontSave;
                s_runtimeKoreanFontAsset = TMP_FontAsset.CreateFontAsset(
                    sourceFont, 36, 4, GlyphRenderMode.SDFAA, 512, 512);
                if (s_runtimeKoreanFontAsset != null)
                {
                    s_runtimeKoreanFontAsset.name = "After333 Runtime Korean Combat Log Font";
                    s_runtimeKoreanFontAsset.hideFlags = HideFlags.HideAndDontSave;
                    s_runtimeKoreanFontAsset.isMultiAtlasTexturesEnabled = true;
                }
            }
            catch
            {
                s_runtimeKoreanFontAsset = null;
            }

            return s_runtimeKoreanFontAsset;
        }

        private static TMP_FontAsset TryFindLoadedKoreanFontAsset()
        {
            if (HasKoreanGlyphs(TMP_Settings.defaultFontAsset))
            {
                return TMP_Settings.defaultFontAsset;
            }

            var fallbacks = TMP_Settings.fallbackFontAssets;
            if (fallbacks != null)
            {
                for (var i = 0; i < fallbacks.Count; i++)
                {
                    if (HasKoreanGlyphs(fallbacks[i])) return fallbacks[i];
                }
            }

            var loaded = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            TMP_FontAsset fallbackCandidate = null;
            for (var i = 0; i < loaded.Length; i++)
            {
                var candidate = loaded[i];
                if (!HasKoreanGlyphs(candidate)) continue;
                if (candidate.name != null &&
                    candidate.name.IndexOf("NotoSansKR-Regular", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return candidate;
                }

                if (fallbackCandidate == null) fallbackCandidate = candidate;
            }

            return fallbackCandidate;
        }

        private static bool HasKoreanGlyphs(TMP_FontAsset font)
        {
            return font != null && font.HasCharacter('전') && font.HasCharacter('투');
        }
    }
}
