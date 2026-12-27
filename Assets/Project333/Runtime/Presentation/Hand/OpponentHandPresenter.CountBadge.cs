using System;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.OwnedCards;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Hand
{
    // #20: Temporary opponent hand count indicator on tap or long-press of the opponent hand area.
    // Lives on a separate runtime sibling Canvas (HideFlags.DontSave) so OpponentHandPresenter's
    // authored card-back hierarchy stays untouched and zero private card data is ever read.
    public sealed partial class OpponentHandPresenter
    {
        public const string CountOverlayObjectName = "OpponentHandCountOverlay";
        public const string CountHitboxObjectName = "OpponentHandCountHitbox";
        public const string CountBadgeObjectName = "OpponentHandCountBadge";
        public const float TapDisplayDurationSeconds = 1.5f;
        public const float HoldThresholdSeconds = 0.25f;
        private const float TapFadeOutSeconds = 0.18f;
        private const float HoldReleaseFadeOutSeconds = 0.14f;
        private const float BadgeHeight = 38f;
        private const float BadgeTopGap = 10f;
        private const float BadgeMinWidth = 148f;
        private const float BadgeMaxWidth = 310f;
        private const float EmptyZoneHitHeight = 72f;
        private const float EmptyZoneMaxWidth = 220f;
        private const float CardIconWidth = 14f;
        private const float CardIconHeight = 18f;
        private const float BadgeHorizontalPadding = 14f;
        private const float BadgeIconTextGap = 8f;
        private const string CountAccentHex = "#FFD86B";

        private static readonly Color BadgeFillColor = new Color(0.018f, 0.043f, 0.087f, 0.94f);
        private static readonly Color BadgeBorderColor = new Color(0.45f, 0.65f, 0.84f, 0.92f);
        private static readonly Color BadgeTextColor = new Color(0.97f, 0.98f, 1f, 1f);

        private static Sprite s_miniCardBackSprite;
        private static OpponentHandPresenter s_activeCountBadgeOwner;

        private GameObject _countOverlayRoot;
        private Canvas _countOverlayCanvas;
        private RectTransform _countContentRoot;
        private RectTransform _countHitboxRect;
        private Image _countHitboxImage;
        private OpponentHandCountRelay _countRelay;
        private RectTransform _countBadgeRect;
        private CanvasGroup _countBadgeCanvasGroup;
        private Image _countBadgeBg;
        private Image _countBadgeBorder;
        private Image _countBadgeIcon;
        private TMP_Text _countBadgeText;

        private bool _isCountInfoSuppressed;
        private bool _isCountBadgeVisible;
        private bool _isCountPointerHeld;
        private float _countPointerDownAt;
        private float _countHideAt;
        private bool _isCountFadingOut;
        private float _countFadeStartedAt;
        private float _countFadeDuration = TapFadeOutSeconds;
        private int _lastBadgeFormattedCount = -1;
        private GameLanguage _lastBadgeLanguage = (GameLanguage)(-1);
        private bool _countLanguageSubscribed;

        // Cached hitbox/badge layout inputs to avoid per-frame RectTransform churn.
        private bool _hasCountLayoutCache;
        private Vector2 _cachedHitboxPos;
        private Vector2 _cachedHitboxSize;
        private Vector2 _cachedBadgePos;
        private Vector2 _cachedBadgeSize;

        // Tracked from ApplyLayout() for exact fan coverage.
        private bool _hasComputedZoneBounds;
        private float _lastZoneLeftBound;
        private float _lastZoneRightBound;
        private float _lastZoneCenterX;
        private float _lastZoneWidth;
        private float _lastFanMinX;
        private float _lastFanMaxX;
        private float _lastFanBottomY;

        public bool IsCountBadgeVisible =>
            _isCountBadgeVisible && _countBadgeRect != null && _countBadgeRect.gameObject.activeSelf;

        public bool IsCountInfoSuppressed => _isCountInfoSuppressed;
        public RectTransform CountHitboxRect => _countHitboxRect;
        public RectTransform CountBadgeRect => _countBadgeRect;
        public string DisplayedCountBadgeText => _countBadgeText != null ? _countBadgeText.text : string.Empty;
        public string DisplayedCountBadgePlainText => FormatCountBadgePlainText(_visibleCardCount);

        public static void HideAnyCountInfo()
        {
            if (s_activeCountBadgeOwner != null)
            {
                s_activeCountBadgeOwner.HideCountInfo();
            }
        }

        public static string FormatCountBadgeText(int count)
        {
            var clamped = Mathf.Max(0, count);
            var key = clamped == 1 ? "battle.opponent_hand_count_singular" : "battle.opponent_hand_count";
            return After333Localization.Tf(key, "<color=" + CountAccentHex + ">" + clamped + "</color>");
        }

        public static string FormatCountBadgePlainText(int count)
        {
            var clamped = Mathf.Max(0, count);
            var key = clamped == 1 ? "battle.opponent_hand_count_singular" : "battle.opponent_hand_count";
            return After333Localization.Tf(key, clamped);
        }

        public void SetCountInfoSuppressed(bool suppressed)
        {
            if (_isCountInfoSuppressed == suppressed)
            {
                return;
            }

            _isCountInfoSuppressed = suppressed;
            if (suppressed)
            {
                HideCountInfo();
            }

            SyncCountOverlayInteractivity();
        }

        public void EnsureCountOverlayForInteraction()
        {
            EnsureCountOverlayHierarchy();
            SyncCountOverlayInteractivity();
            SyncCountOverlayLayout(force: true);
        }

        public void ShowCountInfoTemporarily()
        {
            if (_isCountInfoSuppressed || !isActiveAndEnabled)
            {
                return;
            }

            EnsureCountOverlayHierarchy();
            if (_countBadgeRect == null)
            {
                return;
            }

            var now = Time.unscaledTime;
            _isCountPointerHeld = false;
            _isCountFadingOut = false;
            _countHideAt = now + TapDisplayDurationSeconds;
            ShowCountBadgeVisual();
        }

        public void HideCountInfo()
        {
            _isCountPointerHeld = false;
            _isCountFadingOut = false;
            _isCountBadgeVisible = false;
            _countHideAt = 0f;
            if (ReferenceEquals(s_activeCountBadgeOwner, this))
            {
                s_activeCountBadgeOwner = null;
            }

            if (_countBadgeCanvasGroup != null)
            {
                _countBadgeCanvasGroup.alpha = 0f;
            }

            if (_countBadgeRect != null && _countBadgeRect.gameObject.activeSelf)
            {
                _countBadgeRect.gameObject.SetActive(false);
            }
        }

        internal void HandleCountAreaPointerDown(PointerEventData eventData)
        {
            if (_isCountInfoSuppressed || !isActiveAndEnabled)
            {
                return;
            }

            if (eventData != null && eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            EnsureCountOverlayHierarchy();
            if (_countBadgeRect == null)
            {
                return;
            }

            var now = Time.unscaledTime;
            _isCountPointerHeld = true;
            _countPointerDownAt = now;
            _isCountFadingOut = false;
            _countHideAt = float.PositiveInfinity;
            ShowCountBadgeVisual();
        }

        internal void HandleCountAreaPointerUp(PointerEventData eventData)
        {
            if (!_isCountPointerHeld)
            {
                return;
            }

            var now = Time.unscaledTime;
            var heldSeconds = now - _countPointerDownAt;
            _isCountPointerHeld = false;

            if (!_isCountBadgeVisible)
            {
                return;
            }

            if (heldSeconds >= HoldThresholdSeconds)
            {
                BeginCountFadeOut(now, HoldReleaseFadeOutSeconds);
            }
            else
            {
                _isCountFadingOut = false;
                _countHideAt = now + TapDisplayDurationSeconds;
            }
        }

        internal void HandleCountAreaPointerExit(PointerEventData eventData)
        {
            if (!_isCountPointerHeld)
            {
                return;
            }

            var now = Time.unscaledTime;
            if (now - _countPointerDownAt >= HoldThresholdSeconds)
            {
                _isCountPointerHeld = false;
                BeginCountFadeOut(now, HoldReleaseFadeOutSeconds);
            }
        }

        internal void TickCountBadgeForTests(float currentUnscaledTime)
        {
            AdvanceCountBadgeTimer(currentUnscaledTime);
        }

        private void OnEnable()
        {
            SubscribeCountLanguageChanged();
            SyncCountOverlayInteractivity();
        }

        private void OnDisable()
        {
            UnsubscribeCountLanguageChanged();
            HideCountInfo();
            if (_countOverlayRoot != null && _countOverlayRoot.activeSelf)
            {
                _countOverlayRoot.SetActive(false);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                HideCountInfo();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                HideCountInfo();
            }
        }

        private void Update()
        {
            if (!UnityEngine.Application.isPlaying)
            {
                return;
            }

            if (_isCountBadgeVisible)
            {
                CheckOutsideTapDismiss();
                AdvanceCountBadgeTimer(Time.unscaledTime);
            }
        }

        private void CleanupCountOverlayOnDestroy()
        {
            UnsubscribeCountLanguageChanged();
            HideCountInfo();
            if (_countOverlayRoot != null)
            {
                if (UnityEngine.Application.isPlaying)
                {
                    Destroy(_countOverlayRoot);
                }
                else
                {
                    DestroyImmediate(_countOverlayRoot);
                }

                _countOverlayRoot = null;
                _countOverlayCanvas = null;
                _countContentRoot = null;
                _countHitboxRect = null;
                _countHitboxImage = null;
                _countRelay = null;
                _countBadgeRect = null;
                _countBadgeCanvasGroup = null;
                _countBadgeBg = null;
                _countBadgeBorder = null;
                _countBadgeIcon = null;
                _countBadgeText = null;
            }
        }

        private void NotifyCountChangedForBadge()
        {
            if (UnityEngine.Application.isPlaying && _countOverlayRoot == null)
            {
                EnsureCountOverlayHierarchy();
            }

            if (_countBadgeText != null)
            {
                RefreshCountBadgeTextAndWidth(force: false);
            }

            if (_countOverlayRoot != null)
            {
                SyncCountOverlayLayout(force: false);
            }
        }

        private void ShowCountBadgeVisual()
        {
            SubscribeCountLanguageChanged();
            if (s_activeCountBadgeOwner != null && !ReferenceEquals(s_activeCountBadgeOwner, this))
            {
                s_activeCountBadgeOwner.HideCountInfo();
            }

            s_activeCountBadgeOwner = this;
            _isCountBadgeVisible = true;
            RefreshCountBadgeTextAndWidth(force: true);
            SyncCountOverlayLayout(force: true);

            if (_countBadgeCanvasGroup != null)
            {
                _countBadgeCanvasGroup.alpha = 1f;
            }

            if (_countBadgeRect != null && !_countBadgeRect.gameObject.activeSelf)
            {
                _countBadgeRect.gameObject.SetActive(true);
            }

            if (_countBadgeRect != null)
            {
                _countBadgeRect.SetAsLastSibling();
            }
        }

        private void BeginCountFadeOut(float now, float duration)
        {
            if (!_isCountBadgeVisible)
            {
                return;
            }

            _isCountFadingOut = true;
            _countFadeStartedAt = now;
            _countFadeDuration = Mathf.Max(0.01f, duration);
            if (!UnityEngine.Application.isPlaying)
            {
                HideCountInfo();
            }
        }

        private void AdvanceCountBadgeTimer(float now)
        {
            if (!_isCountBadgeVisible)
            {
                return;
            }

            if (_isCountInfoSuppressed || !isActiveAndEnabled)
            {
                HideCountInfo();
                return;
            }

            if (_isCountPointerHeld)
            {
                return;
            }

            if (!_isCountFadingOut)
            {
                if (now >= _countHideAt)
                {
                    BeginCountFadeOut(now, TapFadeOutSeconds);
                }

                return;
            }

            var t = Mathf.Clamp01((now - _countFadeStartedAt) / Mathf.Max(0.01f, _countFadeDuration));
            if (t >= 1f)
            {
                HideCountInfo();
                return;
            }

            if (_countBadgeCanvasGroup != null)
            {
                _countBadgeCanvasGroup.alpha = 1f - t;
            }
        }

        private void CheckOutsideTapDismiss()
        {
            if (!_isCountBadgeVisible || _isCountPointerHeld)
            {
                return;
            }

            if (UnityEngine.Input.touchCount > 0)
            {
                for (var i = 0; i < UnityEngine.Input.touchCount; i++)
                {
                    var touch = UnityEngine.Input.GetTouch(i);
                    if (touch.phase == TouchPhase.Began && !IsPointInsideCountHitbox(touch.position))
                    {
                        HideCountInfo();
                        return;
                    }
                }

                return;
            }

            if (UnityEngine.Input.GetMouseButtonDown(0))
            {
                var pos = (Vector2)UnityEngine.Input.mousePosition;
                if (!IsPointInsideCountHitbox(pos))
                {
                    HideCountInfo();
                }
            }
        }

        private bool IsPointInsideCountHitbox(Vector2 screenPosition)
        {
            if (_countHitboxRect == null || !_countHitboxRect.gameObject.activeInHierarchy)
            {
                return false;
            }

            var cam = _countOverlayCanvas != null && _countOverlayCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? (_countOverlayCanvas.worldCamera != null ? _countOverlayCanvas.worldCamera : Camera.main)
                : null;
            return RectTransformUtility.RectangleContainsScreenPoint(_countHitboxRect, screenPosition, cam);
        }

        private void SubscribeCountLanguageChanged()
        {
            if (_countLanguageSubscribed)
            {
                return;
            }

            After333Localization.LanguageChanged -= HandleCountBadgeLanguageChanged;
            After333Localization.LanguageChanged += HandleCountBadgeLanguageChanged;
            _countLanguageSubscribed = true;
        }

        private void UnsubscribeCountLanguageChanged()
        {
            if (!_countLanguageSubscribed)
            {
                return;
            }

            After333Localization.LanguageChanged -= HandleCountBadgeLanguageChanged;
            _countLanguageSubscribed = false;
        }

        private void HandleCountBadgeLanguageChanged(GameLanguage _)
        {
            if (_countBadgeText != null)
            {
                RefreshCountBadgeTextAndWidth(force: true);
                SyncCountOverlayLayout(force: true);
            }
        }

        private void SyncCountOverlayInteractivity()
        {
            if (_countOverlayRoot != null)
            {
                var shouldActive = isActiveAndEnabled && gameObject.activeInHierarchy && !_isCountInfoSuppressed;
                if (_countOverlayRoot.activeSelf != shouldActive)
                {
                    _countOverlayRoot.SetActive(shouldActive);
                }
            }

            if (_countHitboxImage != null)
            {
                var allowHit = !_isCountInfoSuppressed && isActiveAndEnabled;
                if (_countHitboxImage.raycastTarget != allowHit)
                {
                    _countHitboxImage.raycastTarget = allowHit;
                }
            }
        }

        private void EnsureCountOverlayHierarchy()
        {
            if (_countOverlayRoot != null)
            {
                return;
            }

            var host = new GameObject(
                CountOverlayObjectName,
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            host.hideFlags = HideFlags.DontSave;
            host.layer = gameObject.layer;
            if (transform.parent != null)
            {
                host.transform.SetParent(transform.parent, false);
            }

            _countOverlayRoot = host;
            _countOverlayCanvas = host.GetComponent<Canvas>();
            _countOverlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _countOverlayCanvas.overrideSorting = true;
            _countOverlayCanvas.sortingOrder = _canvasSortingOrder + 1;

            var scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            var canvasRect = (RectTransform)host.transform;
            canvasRect.anchorMin = Vector2.zero;
            canvasRect.anchorMax = Vector2.one;
            canvasRect.offsetMin = Vector2.zero;
            canvasRect.offsetMax = Vector2.zero;

            var safeAreaRoot = SafeAreaFitter.EnsureCanvasContentRoot(canvasRect, "OpponentHandCountSafeArea");
            var contentGo = new GameObject("OpponentHandCountContent", typeof(RectTransform));
            contentGo.hideFlags = HideFlags.DontSave;
            contentGo.layer = host.layer;
            _countContentRoot = (RectTransform)contentGo.transform;
            _countContentRoot.SetParent(safeAreaRoot, false);
            _countContentRoot.anchorMin = new Vector2(0f, 1f);
            _countContentRoot.anchorMax = new Vector2(1f, 1f);
            _countContentRoot.pivot = new Vector2(0.5f, 1f);
            _countContentRoot.offsetMin = new Vector2(0f, -_topPadding - _handBandHeight);
            _countContentRoot.offsetMax = new Vector2(0f, -_topPadding);

            // Transparent touch hitbox strictly over the opponent hand area.
            var hitGo = new GameObject(
                CountHitboxObjectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(OpponentHandCountRelay));
            hitGo.hideFlags = HideFlags.DontSave;
            hitGo.layer = host.layer;
            _countHitboxRect = (RectTransform)hitGo.transform;
            _countHitboxRect.SetParent(_countContentRoot, false);
            _countHitboxRect.anchorMin = new Vector2(0.5f, 1f);
            _countHitboxRect.anchorMax = new Vector2(0.5f, 1f);
            _countHitboxRect.pivot = new Vector2(0.5f, 1f);
            _countHitboxImage = hitGo.GetComponent<Image>();
            _countHitboxImage.color = Color.clear;
            _countHitboxImage.raycastTarget = !_isCountInfoSuppressed;
            _countRelay = hitGo.GetComponent<OpponentHandCountRelay>();
            _countRelay.Bind(this);

            // Compact dark-navy pixel info pill matching CombatLog & TurnIndicator.
            var badgeGo = new GameObject(
                CountBadgeObjectName,
                typeof(RectTransform),
                typeof(CanvasGroup));
            badgeGo.hideFlags = HideFlags.DontSave;
            badgeGo.layer = host.layer;
            _countBadgeRect = (RectTransform)badgeGo.transform;
            _countBadgeRect.SetParent(_countContentRoot, false);
            _countBadgeRect.anchorMin = new Vector2(0.5f, 1f);
            _countBadgeRect.anchorMax = new Vector2(0.5f, 1f);
            _countBadgeRect.pivot = new Vector2(0.5f, 1f);
            _countBadgeRect.sizeDelta = new Vector2(204f, BadgeHeight);

            _countBadgeCanvasGroup = badgeGo.GetComponent<CanvasGroup>();
            _countBadgeCanvasGroup.alpha = 0f;
            _countBadgeCanvasGroup.interactable = false;
            _countBadgeCanvasGroup.blocksRaycasts = false;

            var bgGo = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bgGo.hideFlags = HideFlags.DontSave;
            bgGo.layer = host.layer;
            var bgRect = (RectTransform)bgGo.transform;
            bgRect.SetParent(_countBadgeRect, false);
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            _countBadgeBg = bgGo.GetComponent<Image>();
            OwnedCardRoundedSprites.ApplySliced(_countBadgeBg, CombatLogPixels.Panel);
            _countBadgeBg.color = BadgeFillColor;
            _countBadgeBg.raycastTarget = false;

            var borderGo = new GameObject("Border", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            borderGo.hideFlags = HideFlags.DontSave;
            borderGo.layer = host.layer;
            var borderRect = (RectTransform)borderGo.transform;
            borderRect.SetParent(_countBadgeRect, false);
            borderRect.anchorMin = Vector2.zero;
            borderRect.anchorMax = Vector2.one;
            borderRect.offsetMin = Vector2.zero;
            borderRect.offsetMax = Vector2.zero;
            _countBadgeBorder = borderGo.GetComponent<Image>();
            OwnedCardRoundedSprites.ApplySliced(_countBadgeBorder, CombatLogPixels.Border);
            _countBadgeBorder.color = BadgeBorderColor;
            _countBadgeBorder.raycastTarget = false;

            var iconGo = new GameObject("CardBackIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconGo.hideFlags = HideFlags.DontSave;
            iconGo.layer = host.layer;
            var iconRect = (RectTransform)iconGo.transform;
            iconRect.SetParent(_countBadgeRect, false);
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(BadgeHorizontalPadding, 0f);
            iconRect.sizeDelta = new Vector2(CardIconWidth, CardIconHeight);
            _countBadgeIcon = iconGo.GetComponent<Image>();
            _countBadgeIcon.sprite = GetMiniCardBackSprite();
            _countBadgeIcon.preserveAspect = true;
            _countBadgeIcon.color = Color.white;
            _countBadgeIcon.raycastTarget = false;

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            labelGo.hideFlags = HideFlags.DontSave;
            labelGo.layer = host.layer;
            var labelRect = (RectTransform)labelGo.transform;
            labelRect.SetParent(_countBadgeRect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(BadgeHorizontalPadding + CardIconWidth + BadgeIconTextGap, 2f);
            labelRect.offsetMax = new Vector2(-BadgeHorizontalPadding, -2f);
            _countBadgeText = labelGo.GetComponent<TextMeshProUGUI>();
            var font = ResolveCountBadgeFont();
            if (font != null) _countBadgeText.font = font;
            _countBadgeText.fontSize = 18f;
            _countBadgeText.enableAutoSizing = true;
            _countBadgeText.fontSizeMin = 12f;
            _countBadgeText.fontSizeMax = 18f;
            _countBadgeText.alignment = TextAlignmentOptions.MidlineLeft;
            _countBadgeText.textWrappingMode = TextWrappingModes.NoWrap;
            _countBadgeText.overflowMode = TextOverflowModes.Overflow;
            _countBadgeText.richText = true;
            _countBadgeText.color = BadgeTextColor;
            _countBadgeText.raycastTarget = false;

            badgeGo.SetActive(false);
            RefreshCountBadgeTextAndWidth(force: true);
            SyncCountOverlayInteractivity();
        }

        private void RefreshCountBadgeTextAndWidth(bool force)
        {
            if (_countBadgeText == null)
            {
                return;
            }

            var currentLang = After333Localization.CurrentLanguage;
            if (!force && _lastBadgeFormattedCount == _visibleCardCount && _lastBadgeLanguage == currentLang)
            {
                return;
            }

            _lastBadgeFormattedCount = _visibleCardCount;
            _lastBadgeLanguage = currentLang;
            var formatted = FormatCountBadgeText(_visibleCardCount);
            if (!string.Equals(_countBadgeText.text, formatted, StringComparison.Ordinal))
            {
                _countBadgeText.text = formatted;
            }

            _hasCountLayoutCache = false;
        }

        private void SyncCountOverlayLayout(bool force)
        {
            if (_countOverlayRoot == null || _countContentRoot == null || _countHitboxRect == null || _countBadgeRect == null)
            {
                return;
            }

            if (_countOverlayCanvas != null && _countOverlayCanvas.sortingOrder != _canvasSortingOrder + 1)
            {
                _countOverlayCanvas.sortingOrder = _canvasSortingOrder + 1;
            }

            var targetOffsetMin = new Vector2(0f, -_topPadding - _handBandHeight);
            var targetOffsetMax = new Vector2(0f, -_topPadding);
            if (_countContentRoot.offsetMin != targetOffsetMin) _countContentRoot.offsetMin = targetOffsetMin;
            if (_countContentRoot.offsetMax != targetOffsetMax) _countContentRoot.offsetMax = targetOffsetMax;

            // Keep top edge pinned to the safe area top even when _topPadding is negative (clipped hand).
            var safeTopY = _topPadding;
            float zoneLeft;
            float zoneRight;
            float zoneCenterX;
            float zoneWidth;
            if (_hasComputedZoneBounds)
            {
                zoneLeft = _lastZoneLeftBound;
                zoneRight = _lastZoneRightBound;
                zoneCenterX = _lastZoneCenterX;
                zoneWidth = _lastZoneWidth;
            }
            else if (TryComputeDockedBounds(out zoneLeft, out zoneRight, out zoneCenterX, out zoneWidth))
            {
                _hasComputedZoneBounds = true;
                _lastZoneLeftBound = zoneLeft;
                _lastZoneRightBound = zoneRight;
                _lastZoneCenterX = zoneCenterX;
                _lastZoneWidth = zoneWidth;
            }
            else
            {
                var fallbackWidth = _handRoot != null && _handRoot.rect.width > 1f
                    ? _handRoot.rect.width * _handWidthFactor
                    : 640f;
                zoneCenterX = 0f;
                zoneWidth = fallbackWidth;
                zoneLeft = -fallbackWidth * 0.5f;
                zoneRight = fallbackWidth * 0.5f;
            }

            // Compute touch hitbox tightly around visible card backs (or top strip when 0 cards) within [zoneLeft, zoneRight].
            float hitCenterX;
            float hitWidth;
            float hitBottomY;
            if (_visibleCardCount > 0 && _lastFanMaxX > _lastFanMinX)
            {
                var paddedMin = Mathf.Max(zoneLeft, _lastFanMinX - 10f);
                var paddedMax = Mathf.Min(zoneRight, _lastFanMaxX + 10f);
                hitWidth = Mathf.Max(80f, paddedMax - paddedMin);
                hitCenterX = (paddedMin + paddedMax) * 0.5f;
                hitBottomY = Mathf.Min(safeTopY - 56f, _lastFanBottomY - 6f);
            }
            else
            {
                hitWidth = Mathf.Clamp(zoneWidth - 12f, 96f, EmptyZoneMaxWidth);
                hitCenterX = zoneCenterX;
                hitBottomY = safeTopY - EmptyZoneHitHeight;
            }

            var hitHeight = Mathf.Clamp(safeTopY - hitBottomY, 56f, 178f);
            var hitPos = new Vector2(hitCenterX, safeTopY);
            var hitSize = new Vector2(hitWidth, hitHeight);

            // Compute compact pixel info badge width & clamped position directly beneath the opponent hand.
            var textPrefW = 0f;
            if (_countBadgeText != null)
            {
                var plain = FormatCountBadgePlainText(_visibleCardCount);
                var measured = _countBadgeText.GetPreferredValues(plain).x;
                textPrefW = measured > 1f ? Mathf.Ceil(measured) + 4f : plain.Length * 11f;
            }

            var maxAllowedWidth = _hasComputedZoneBounds
                ? Mathf.Max(136f, Mathf.Min(BadgeMaxWidth, zoneWidth - 6f))
                : BadgeMaxWidth;
            var desiredBadgeWidth = BadgeHorizontalPadding * 2f + CardIconWidth + BadgeIconTextGap + textPrefW;
            var badgeWidth = Mathf.Clamp(desiredBadgeWidth, Mathf.Min(BadgeMinWidth, maxAllowedWidth), maxAllowedWidth);

            var halfBadge = badgeWidth * 0.5f;
            var minCenter = zoneLeft + halfBadge + 2f;
            var maxCenter = zoneRight - halfBadge - 2f;
            var badgeCenterX = minCenter <= maxCenter
                ? Mathf.Clamp(hitCenterX, minCenter, maxCenter)
                : zoneCenterX;

            // Place badge directly below the opponent hand bottom, staying clear above the top-center hourglass.
            var badgeTopY = Mathf.Max(safeTopY - hitHeight - BadgeTopGap, safeTopY - 166f);
            var badgePos = new Vector2(Mathf.Round(badgeCenterX), Mathf.Round(badgeTopY));
            var badgeSize = new Vector2(Mathf.Round(badgeWidth), BadgeHeight);

            if (!force && _hasCountLayoutCache &&
                (hitPos - _cachedHitboxPos).sqrMagnitude < 0.25f &&
                (hitSize - _cachedHitboxSize).sqrMagnitude < 0.25f &&
                (badgePos - _cachedBadgePos).sqrMagnitude < 0.25f &&
                (badgeSize - _cachedBadgeSize).sqrMagnitude < 0.25f)
            {
                return;
            }

            _hasCountLayoutCache = true;
            _cachedHitboxPos = hitPos;
            _cachedHitboxSize = hitSize;
            _cachedBadgePos = badgePos;
            _cachedBadgeSize = badgeSize;

            _countHitboxRect.anchoredPosition = hitPos;
            _countHitboxRect.sizeDelta = hitSize;
            _countBadgeRect.anchoredPosition = badgePos;
            _countBadgeRect.sizeDelta = badgeSize;
        }

        private static TMP_FontAsset ResolveCountBadgeFont()
        {
            var pixelFont = CardFaceTmpResources.CardFontAsset;
            if (pixelFont != null)
            {
                return pixelFont;
            }

            return CombatLogTextView.ResolveRuntimeKoreanFontAsset();
        }

        private static Sprite GetMiniCardBackSprite()
        {
            if (s_miniCardBackSprite != null)
            {
                return s_miniCardBackSprite;
            }

            var art = new[]
            {
                ".OOOOOOOOOOOO.",
                "OGGGGGGGGGGGGO",
                "OGNNNNNNNNNNGO",
                "OGNBBBBBBBBNG0",
                "OGNBBGGGGGBNGO",
                "OGNBGCCCCGBNGO",
                "OGNBGCKKCGBNGO",
                "OGNGCKYYKCGNGO",
                "OGNGCKYYKCGNGO",
                "OGNGCKYYKCGNGO",
                "OGNBGCKKCGBNGO",
                "OGNBGCCCCGBNGO",
                "OGNBBGGGGGBNGO",
                "OGNBBBBBBBBNG0",
                "OGNNNNNNNNNNGO",
                "OGGGGGGGGGGGGO",
                ".OOOOOOOOOOOO.",
                "..............",
            };

            const int width = 14;
            const int height = 18;
            var pixels = new Color32[width * height];
            var outline = new Color32(10, 15, 26, 255);
            var gold = new Color32(236, 194, 92, 255);
            var navy = new Color32(18, 34, 62, 255);
            var blue = new Color32(34, 62, 108, 255);
            var cyan = new Color32(94, 211, 255, 255);
            var brightGold = new Color32(255, 232, 138, 255);
            var darkCenter = new Color32(24, 52, 86, 255);

            for (var y = 0; y < height; y++)
            {
                var row = art[y];
                for (var x = 0; x < width; x++)
                {
                    pixels[(height - 1 - y) * width + x] = row[x] switch
                    {
                        'O' or '0' => outline,
                        'G' => gold,
                        'N' => navy,
                        'B' => blue,
                        'C' => cyan,
                        'Y' => brightGold,
                        'K' => darkCenter,
                        _ => default,
                    };
                }
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "OpponentHandMiniCardBack_Tex",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            s_miniCardBackSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect);
            s_miniCardBackSprite.name = "OpponentHandMiniCardBack";
            s_miniCardBackSprite.hideFlags = HideFlags.HideAndDontSave;
            return s_miniCardBackSprite;
        }

        private sealed class OpponentHandCountRelay : MonoBehaviour,
            IPointerDownHandler,
            IPointerUpHandler,
            IPointerExitHandler
        {
            private OpponentHandPresenter _owner;

            public void Bind(OpponentHandPresenter owner) => _owner = owner;

            public void OnPointerDown(PointerEventData eventData) => _owner?.HandleCountAreaPointerDown(eventData);
            public void OnPointerUp(PointerEventData eventData) => _owner?.HandleCountAreaPointerUp(eventData);
            public void OnPointerExit(PointerEventData eventData) => _owner?.HandleCountAreaPointerExit(eventData);
        }
    }
}
