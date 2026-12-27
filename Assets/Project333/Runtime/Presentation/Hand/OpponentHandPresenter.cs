using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Hand
{
    [DisallowMultipleComponent]
    public sealed partial class OpponentHandPresenter : MonoBehaviour
    {
        private const string DefaultCardBackResourcePath = "Project333/CardArtwork/OpponentCardBack";
        private const string SafeAreaRootName = "OpponentHandSafeArea";
        private const string HandRootName = "OpponentHandRoot";
        private const string CardBackObjectPrefix = "OpponentCardBack_";

        [Header("References")]
        [SerializeField] private Canvas _canvas;
        [SerializeField] private RectTransform _handRoot;
        [SerializeField] private Sprite _cardBackSprite;
        [SerializeField] private Texture2D _cardBackTexture;
        [SerializeField] private string _cardBackResourcePath = DefaultCardBackResourcePath;
        [SerializeField] private Image[] _cardBackImages = Array.Empty<Image>();

        [Header("Top Hand Layout")]
        [SerializeField] private Vector2 _cardSize = new Vector2(120f, 160f);
        [Tooltip("Distance from the top safe-area edge. Negative values intentionally clip the opponent hand above the screen.")]
        [SerializeField] private float _topPadding = 12f;
        [SerializeField] private float _handBandHeight = 205f;
        [SerializeField] [Range(0.35f, 1f)] private float _handWidthFactor = 0.66f;
        [SerializeField] private float _minSpacing = 36f;
        [SerializeField] private float _maxSpacing = 74f;
        [SerializeField] private float _maxRotationDegrees = 12f;
        [SerializeField] private float _arcDepth = 24f;
        [SerializeField] private float _edgeLift = 10f;
        [SerializeField] private float _minimumLargeHandScale = 0.78f;
        [SerializeField] private int _canvasSortingOrder = 45;

        [Header("Top-Right Docked Layout")]
        [SerializeField] [Range(0.45f, 1f)] private float _dockedHandScale = 0.94f;
        [SerializeField] [Range(0.35f, 0.9f)] private float _minDockedHandScale = 0.54f;
        [SerializeField] private float _dockedLeftGap = 16f;
        [SerializeField] private float _dockedRightGap = 14f;

        private int _visibleCardCount;
        private Sprite _generatedCardBackSprite;
        private Texture2D _generatedSpriteSource;
        private BoardPresenter _boardPresenter;
        private CombatLogTextView _combatLogTextView;
        private float _currentAppliedScale = 1f;

        // CC-20261219-08: opponent intent. One card back lifts toward the board while the opponent picks a card
        // (server-AI telegraph now; PvP intents later). Which slot is cosmetic: the server never reveals it.
        [Header("Intent Lift")]
        [SerializeField] private float _intentLiftDistance = 26f; // 46 -> 26: user 2026-12-19, lift less (CC-20261219-13).
        [SerializeField] private float _intentLiftScale = 1.07f;
        [SerializeField] private float _intentLiftSeconds = 0.12f;
        private int _liftedSlot = -1;
        private int _liftAnimatingSlot = -1;
        private float _liftProgress;
        private bool _hasIdleLayoutCache;
        private int _cachedLayoutCardCount = -1;
        private int _cachedLayoutLiftSlot = int.MinValue;
        private float _cachedLayoutLiftProgress = -1f;
        private Vector2Int _cachedLayoutScreenSize;
        private Vector2 _cachedLayoutHandRootSize;
        private bool _cachedLayoutHasDocked;
        private float _cachedLayoutLeftBound;
        private float _cachedLayoutRightBound;
        internal int LayoutMutationCount { get; private set; }
        internal int ApplyLayoutFullCount { get; private set; }

        public int LiftedSlot => _liftedSlot;
        public float LiftProgress => _liftProgress;

        public int BeginIntentLift(int slot = -1)
        {
            if (_visibleCardCount <= 0) return -1;
            // A relayed slot past the backs on screen lifts the last one (CC-20261219-11); -1 picks one at random.
            _liftedSlot = slot >= 0 ? Mathf.Min(slot, _visibleCardCount - 1) : UnityEngine.Random.Range(0, _visibleCardCount);
            if (_liftAnimatingSlot != _liftedSlot) _liftProgress = 0f; // Another card back rises from the hand.
            _liftAnimatingSlot = _liftedSlot;
            return _liftedSlot;
        }

        public void EndIntentLift() => _liftedSlot = -1;

        public bool TryGetCardBackScreenPosition(int slot, out Vector2 screenPosition)
        {
            screenPosition = default;
            if (_cardBackImages == null || slot < 0 || slot >= _cardBackImages.Length || _cardBackImages[slot] == null) return false;
            var rect = _cardBackImages[slot].rectTransform;
            var canvas = rect.GetComponentInParent<Canvas>();
            var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera != null ? canvas.worldCamera : Camera.main
                : null;
            screenPosition = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
            return true;
        }

        private void AdvanceIntentLift(float deltaTime)
        {
            var target = _liftedSlot >= 0 ? 1f : 0f;
            _liftProgress = Mathf.MoveTowards(_liftProgress, target, deltaTime / Mathf.Max(0.01f, _intentLiftSeconds));
            if (_liftProgress <= 0f && _liftedSlot < 0) _liftAnimatingSlot = -1;
        }

        private bool ApplyCardBackTransform(
            RectTransform rectTransform,
            Vector2 targetSize,
            Vector2 targetPosition,
            Quaternion targetRotation,
            Vector3 targetScale)
        {
            var changed = false;
            if (rectTransform.sizeDelta != targetSize)
            {
                rectTransform.sizeDelta = targetSize;
                changed = true;
            }

            if (rectTransform.anchoredPosition != targetPosition)
            {
                rectTransform.anchoredPosition = targetPosition;
                changed = true;
            }

            if (rectTransform.localRotation != targetRotation)
            {
                rectTransform.localRotation = targetRotation;
                changed = true;
            }

            if (rectTransform.localScale != targetScale)
            {
                rectTransform.localScale = targetScale;
                changed = true;
            }

            return changed;
        }

        private void ApplyCardBackSiblings(int activeCount, int activeLiftSlot)
        {
            var nextSiblingIndex = 0;
            for (var i = 0; i < activeCount; i++)
            {
                if (i == activeLiftSlot) continue;
                var image = _cardBackImages[i];
                if (image == null) continue;
                var rt = image.rectTransform;
                if (rt.GetSiblingIndex() != nextSiblingIndex)
                {
                    rt.SetSiblingIndex(nextSiblingIndex);
                    LayoutMutationCount++;
                }

                nextSiblingIndex++;
            }

            if (activeLiftSlot >= 0 && activeLiftSlot < activeCount)
            {
                var liftedImage = _cardBackImages[activeLiftSlot];
                if (liftedImage != null)
                {
                    var rt = liftedImage.rectTransform;
                    var parent = rt.parent;
                    if (parent != null && rt.GetSiblingIndex() != parent.childCount - 1)
                    {
                        rt.SetAsLastSibling();
                        LayoutMutationCount++;
                    }
                }
            }
        }

        public int VisibleCardCount => _visibleCardCount;
        public bool IsDockedTopRight { get; private set; }
        public float CurrentAppliedScale => _currentAppliedScale;

        public float CardBottomDistanceFromTop => (_topPadding + _cardSize.y) * _currentAppliedScale;

        private void Awake()
        {
            EnsureVisualHierarchy();
            ResolveCardBackSprite();
            ApplyCardBackVisuals();
            ApplyVisibleCardCount();
            ApplyLayout(force: true);
        }

        private void LateUpdate()
        {
            if (!UnityEngine.Application.isPlaying)
            {
                return;
            }

            if (_liftedSlot >= 0 || _liftAnimatingSlot >= 0 || _liftProgress > 0f)
            {
                AdvanceIntentLift(Time.unscaledDeltaTime);
            }

            ApplyLayout(force: false);
        }

        private void OnValidate()
        {
            _cardSize.x = Mathf.Max(1f, _cardSize.x);
            _cardSize.y = Mathf.Max(1f, _cardSize.y);
            _handBandHeight = Mathf.Max(_cardSize.y, _handBandHeight);
            _minSpacing = Mathf.Max(0f, _minSpacing);
            _maxSpacing = Mathf.Max(_minSpacing, _maxSpacing);
            _maxRotationDegrees = Mathf.Max(0f, _maxRotationDegrees);
            _arcDepth = Mathf.Max(0f, _arcDepth);
            _edgeLift = Mathf.Max(0f, _edgeLift);
            _minimumLargeHandScale = Mathf.Clamp(_minimumLargeHandScale, 0.1f, 1f);
            _dockedHandScale = Mathf.Clamp(_dockedHandScale, 0.45f, 1f);
            _minDockedHandScale = Mathf.Clamp(_minDockedHandScale, 0.35f, _dockedHandScale);
            _dockedLeftGap = Mathf.Max(0f, _dockedLeftGap);
            _dockedRightGap = Mathf.Max(0f, _dockedRightGap);

            ConfigureCanvas();
            ConfigureHandRoot();
            ResolveCardBackSprite();
            ApplyCardBackVisuals();
            ApplyVisibleCardCount();
            ApplyLayout(force: true);
        }

        private void OnDestroy()
        {
            CleanupCountOverlayOnDestroy();
            if (_generatedCardBackSprite == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying)
            {
                Destroy(_generatedCardBackSprite);
            }
            else
            {
                DestroyImmediate(_generatedCardBackSprite);
            }

            _generatedCardBackSprite = null;
            _generatedSpriteSource = null;
        }

        public void Present(HandState opponentHand)
        {
            PresentCount(opponentHand?.Count ?? 0);
        }

        public void PresentCount(int opponentHandCount)
        {
            _visibleCardCount = Mathf.Clamp(
                opponentHandCount,
                0,
                PlayerState.AbsoluteMaxHandSize);

            EnsureVisualHierarchy();
            ResolveCardBackSprite();
            ApplyCardBackVisuals();
            ApplyVisibleCardCount();
            ApplyLayout(force: true);
            NotifyCountChangedForBadge();
        }

        [ContextMenu("Ensure Editable Opponent Hand Slots")]
        public void EnsureEditableCardBackSlots()
        {
            EnsureVisualHierarchy();
            ResolveCardBackSprite();
            ApplyCardBackVisuals();
            ApplyVisibleCardCount();
            ApplyLayout(force: true);
        }

        private void EnsureVisualHierarchy()
        {
            EnsureCanvas();
            EnsureHandRoot();
            EnsureCardBackSlots();
        }

        private void EnsureCanvas()
        {
            if (_canvas == null)
            {
                _canvas = GetComponent<Canvas>();
            }

            if (_canvas == null)
            {
                _canvas = gameObject.AddComponent<Canvas>();
            }

            if (GetComponent<CanvasScaler>() == null)
            {
                gameObject.AddComponent<CanvasScaler>();
            }

            ConfigureCanvas();
        }

        private void ConfigureCanvas()
        {
            if (_canvas == null)
            {
                return;
            }

            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.overrideSorting = true;
            _canvas.sortingOrder = _canvasSortingOrder;

            var scaler = _canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 1f;
            }

            if (_canvas.transform is RectTransform canvasRect)
            {
                canvasRect.anchorMin = Vector2.zero;
                canvasRect.anchorMax = Vector2.one;
                canvasRect.offsetMin = Vector2.zero;
                canvasRect.offsetMax = Vector2.zero;
            }
        }

        private void EnsureHandRoot()
        {
            if (_canvas == null)
            {
                return;
            }

            var canvasRect = _canvas.transform as RectTransform;
            var safeAreaRoot = SafeAreaFitter.EnsureCanvasContentRoot(canvasRect, SafeAreaRootName);
            if (_handRoot == null && safeAreaRoot != null)
            {
                _handRoot = safeAreaRoot.Find(HandRootName) as RectTransform;
            }

            if (_handRoot == null && safeAreaRoot != null)
            {
                var handRootObject = new GameObject(HandRootName, typeof(RectTransform));
                _handRoot = handRootObject.GetComponent<RectTransform>();
                _handRoot.SetParent(safeAreaRoot, false);
            }

            ConfigureHandRoot();
        }

        private void ConfigureHandRoot()
        {
            if (_handRoot == null)
            {
                return;
            }

            _handRoot.anchorMin = new Vector2(0f, 1f);
            _handRoot.anchorMax = new Vector2(1f, 1f);
            _handRoot.pivot = new Vector2(0.5f, 1f);
            _handRoot.offsetMin = new Vector2(0f, -_topPadding - _handBandHeight);
            _handRoot.offsetMax = new Vector2(0f, -_topPadding);
        }

        private void EnsureCardBackSlots()
        {
            if (_handRoot == null)
            {
                return;
            }

            if (_cardBackImages == null || _cardBackImages.Length != PlayerState.AbsoluteMaxHandSize)
            {
                _cardBackImages = new Image[PlayerState.AbsoluteMaxHandSize];
            }

            for (var i = 0; i < _cardBackImages.Length; i++)
            {
                var image = _cardBackImages[i];
                if (image == null)
                {
                    var childName = $"{CardBackObjectPrefix}{i:00}";
                    var existing = _handRoot.Find(childName);
                    if (existing != null)
                    {
                        image = existing.GetComponent<Image>();
                    }

                    if (image == null)
                    {
                        var cardObject = new GameObject(
                            childName,
                            typeof(RectTransform),
                            typeof(CanvasRenderer),
                            typeof(Image));
                        var cardRect = cardObject.GetComponent<RectTransform>();
                        cardRect.SetParent(_handRoot, false);
                        image = cardObject.GetComponent<Image>();
                    }

                    _cardBackImages[i] = image;
                }

                ConfigureCardBackImage(image);
            }
        }

        private void ConfigureCardBackImage(Image image)
        {
            if (image == null)
            {
                return;
            }

            image.raycastTarget = false;
            image.preserveAspect = true;
            image.type = Image.Type.Simple;
            image.color = Color.white;

            var rectTransform = image.rectTransform;
            rectTransform.anchorMin = new Vector2(0.5f, 1f);
            rectTransform.anchorMax = new Vector2(0.5f, 1f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.sizeDelta = _cardSize;
        }

        private void ResolveCardBackSprite()
        {
            if (_cardBackSprite != null)
            {
                return;
            }

            if (!string.IsNullOrWhiteSpace(_cardBackResourcePath))
            {
                _cardBackSprite = Resources.Load<Sprite>(_cardBackResourcePath);
                if (_cardBackSprite != null)
                {
                    return;
                }
            }

            if (_cardBackTexture == null && !string.IsNullOrWhiteSpace(_cardBackResourcePath))
            {
                _cardBackTexture = Resources.Load<Texture2D>(_cardBackResourcePath);
            }

            if (_cardBackTexture == null)
            {
                return;
            }

            if (_generatedCardBackSprite != null && _generatedSpriteSource == _cardBackTexture)
            {
                _cardBackSprite = _generatedCardBackSprite;
                return;
            }

            if (_generatedCardBackSprite != null)
            {
                if (UnityEngine.Application.isPlaying)
                {
                    Destroy(_generatedCardBackSprite);
                }
                else
                {
                    DestroyImmediate(_generatedCardBackSprite);
                }
            }

            _generatedCardBackSprite = Sprite.Create(
                _cardBackTexture,
                new Rect(0f, 0f, _cardBackTexture.width, _cardBackTexture.height),
                new Vector2(0.5f, 0.5f),
                100f);
            _generatedCardBackSprite.name = $"{_cardBackTexture.name}_RuntimeSprite";
            _generatedSpriteSource = _cardBackTexture;
            _cardBackSprite = _generatedCardBackSprite;
        }

        private void ApplyCardBackVisuals()
        {
            if (_cardBackImages == null)
            {
                return;
            }

            for (var i = 0; i < _cardBackImages.Length; i++)
            {
                var image = _cardBackImages[i];
                if (image == null)
                {
                    continue;
                }

                // Keep each authored back, including currently hidden hand slots.
                if (image.sprite == null) image.sprite = _cardBackSprite;
            }
        }

        private void ApplyVisibleCardCount()
        {
            if (_cardBackImages == null)
            {
                return;
            }

            for (var i = 0; i < _cardBackImages.Length; i++)
            {
                var image = _cardBackImages[i];
                if (image != null)
                {
                    image.gameObject.SetActive(i < _visibleCardCount);
                }
            }
        }

        private bool TryComputeDockedZone(out float zoneCenterX, out float zoneWidth)
        {
            return TryComputeDockedBounds(out _, out _, out zoneCenterX, out zoneWidth);
        }

        private bool TryComputeDockedBounds(out float leftBound, out float rightBound, out float zoneCenterX, out float zoneWidth)
        {
            leftBound = 0f;
            rightBound = 0f;
            zoneCenterX = 0f;
            zoneWidth = 0f;
            if (_handRoot == null)
            {
                return false;
            }

            if (_boardPresenter == null)
            {
                _boardPresenter = FindFirstObjectByType<BoardPresenter>();
            }

            if (_boardPresenter == null ||
                !_boardPresenter.TryGetOpponentTilesLeftEdgeWorldPosition(out var opponentLeftWorld))
            {
                return false;
            }

            if (_combatLogTextView == null)
            {
                _combatLogTextView = FindFirstObjectByType<CombatLogTextView>();
            }

            var hasPlayerRight = _boardPresenter.TryGetPlayerTilesRightEdgeWorldPosition(out var playerRightWorld);
            rightBound = _handRoot.InverseTransformPoint(opponentLeftWorld).x - _dockedRightGap;

            if (_combatLogTextView != null && _combatLogTextView.TryGetRightEdgeWorldPosition(out var combatLogRightWorld))
            {
                leftBound = _handRoot.InverseTransformPoint(combatLogRightWorld).x + _dockedLeftGap;
                if (hasPlayerRight)
                {
                    var minLeft = _handRoot.InverseTransformPoint(playerRightWorld).x + _dockedLeftGap;
                    if (leftBound < minLeft) leftBound = minLeft;
                }
            }
            else if (hasPlayerRight)
            {
                var playerRightX = _handRoot.InverseTransformPoint(playerRightWorld).x;
                leftBound = Mathf.Lerp(playerRightX, rightBound, 0.40f);
            }
            else
            {
                leftBound = 0f;
            }

            zoneWidth = Mathf.Max(120f, rightBound - leftBound);
            zoneCenterX = (leftBound + rightBound) * 0.5f;
            return true;
        }

        private void ApplyLayout(bool force = false)
        {
            if (_handRoot == null || _cardBackImages == null)
            {
                return;
            }

            var hasDocked = TryComputeDockedBounds(out var leftBound, out var rightBound, out var zoneCenterX, out var zoneWidth);
            var screenSize = new Vector2Int(Screen.width, Screen.height);
            var handRootSize = _handRoot.rect.size;
            var activeLiftKey = _liftAnimatingSlot >= 0 && _liftProgress > 0f ? _liftAnimatingSlot : -1;

            if (!force &&
                UnityEngine.Application.isPlaying &&
                _hasIdleLayoutCache &&
                _cachedLayoutCardCount == _visibleCardCount &&
                _cachedLayoutLiftSlot == activeLiftKey &&
                Mathf.Approximately(_cachedLayoutLiftProgress, _liftProgress) &&
                _cachedLayoutScreenSize == screenSize &&
                (_cachedLayoutHandRootSize - handRootSize).sqrMagnitude < 0.25f &&
                _cachedLayoutHasDocked == hasDocked &&
                (!hasDocked ||
                 (Mathf.Abs(_cachedLayoutLeftBound - leftBound) < 0.25f &&
                  Mathf.Abs(_cachedLayoutRightBound - rightBound) < 0.25f)))
            {
                return;
            }

            _hasIdleLayoutCache = true;
            _cachedLayoutCardCount = _visibleCardCount;
            _cachedLayoutLiftSlot = activeLiftKey;
            _cachedLayoutLiftProgress = _liftProgress;
            _cachedLayoutScreenSize = screenSize;
            _cachedLayoutHandRootSize = handRootSize;
            _cachedLayoutHasDocked = hasDocked;
            _cachedLayoutLeftBound = leftBound;
            _cachedLayoutRightBound = rightBound;
            ApplyLayoutFullCount++;

            if (_visibleCardCount <= 0)
            {
                if (hasDocked)
                {
                    IsDockedTopRight = true;
                    _hasComputedZoneBounds = true;
                    _lastZoneLeftBound = leftBound;
                    _lastZoneRightBound = rightBound;
                    _lastZoneCenterX = zoneCenterX;
                    _lastZoneWidth = zoneWidth;
                }
                else
                {
                    IsDockedTopRight = false;
                    _hasComputedZoneBounds = false;
                }

                _lastFanMinX = 0f;
                _lastFanMaxX = 0f;
                _lastFanBottomY = 0f;
                SyncCountOverlayLayout(force: false);
                return;
            }

            // User 2026-12-04: when the battle board is present, dock the opponent hand into the top-right
            // portion of the center space (to the right of the combat log, left of opponent tiles) and scale
            // down smoothly whenever the remaining space is tight.
            if (hasDocked)
            {
                IsDockedTopRight = true;
                _hasComputedZoneBounds = true;
                _lastZoneLeftBound = leftBound;
                _lastZoneRightBound = rightBound;
                _lastZoneCenterX = zoneCenterX;
                _lastZoneWidth = zoneWidth;
                // Scale dynamically with the available top-right zone width (wider when combat log is narrower).
                var cardScale = Mathf.Clamp(zoneWidth / 520f, _minDockedHandScale, _dockedHandScale);
                var cardFootprintFactor = 1.10f;
                var spacing = 0f;
                if (_visibleCardCount > 1)
                {
                    var maxCenterSpan = Mathf.Max(0f, zoneWidth - _cardSize.x * cardFootprintFactor * cardScale);
                    var fitSpacing = maxCenterSpan / (_visibleCardCount - 1);
                    var scaledMinSpacing = _minSpacing * cardScale;
                    var scaledMaxSpacing = _maxSpacing * cardScale;
                    if (fitSpacing < scaledMinSpacing)
                    {
                        var denominator = (_visibleCardCount - 1) * _minSpacing + _cardSize.x * cardFootprintFactor;
                        var fitScale = denominator > 0.01f ? zoneWidth / denominator : cardScale;
                        cardScale = Mathf.Clamp(fitScale, _minDockedHandScale, cardScale);
                        maxCenterSpan = Mathf.Max(0f, zoneWidth - _cardSize.x * cardFootprintFactor * cardScale);
                        spacing = Mathf.Min(_maxSpacing * cardScale, maxCenterSpan / (_visibleCardCount - 1));
                    }
                    else
                    {
                        spacing = Mathf.Clamp(fitSpacing, scaledMinSpacing, scaledMaxSpacing);
                    }
                }

                _currentAppliedScale = cardScale;
                var scaledHalfHeight = _cardSize.y * 0.5f * cardScale;
                var topCompensation = _topPadding < 0f ? -_topPadding * (1f - cardScale) : 0f;
                var dockedBaseY = -(scaledHalfHeight + topCompensation);

                var activeCount = Mathf.Min(_visibleCardCount, _cardBackImages.Length);
                var activeLiftSlot = _liftAnimatingSlot >= 0 && _liftAnimatingSlot < activeCount && _liftProgress > 0f
                    ? _liftAnimatingSlot
                    : -1;
                var liftedEased = activeLiftSlot >= 0 ? Mathf.SmoothStep(0f, 1f, _liftProgress) : 0f;
                var fanMinX = float.PositiveInfinity;
                var fanMaxX = float.NegativeInfinity;
                var fanBottomY = float.PositiveInfinity;
                var scaledHalfWidth = _cardSize.x * 0.5f * cardScale;

                for (var i = 0; i < activeCount; i++)
                {
                    var image = _cardBackImages[i];
                    if (image == null)
                    {
                        continue;
                    }

                    var layout = HandPresenterLayout.CalculateFanLayoutWithSpacing(
                        _visibleCardCount,
                        i,
                        spacing,
                        _maxRotationDegrees,
                        _arcDepth * cardScale,
                        _edgeLift * cardScale,
                        1f);

                    var pos = new Vector2(
                        zoneCenterX + layout.AnchoredPosition.x,
                        dockedBaseY - layout.AnchoredPosition.y);
                    var scale = Vector3.one * cardScale;
                    if (i == activeLiftSlot)
                    {
                        pos.y -= _intentLiftDistance * cardScale * liftedEased;
                        scale *= Mathf.Lerp(1f, _intentLiftScale, liftedEased);
                    }

                    fanMinX = Mathf.Min(fanMinX, pos.x - scaledHalfWidth);
                    fanMaxX = Mathf.Max(fanMaxX, pos.x + scaledHalfWidth);
                    fanBottomY = Mathf.Min(fanBottomY, pos.y - scaledHalfHeight);

                    var rot = Quaternion.Euler(0f, 0f, -layout.RotationDegrees);
                    if (ApplyCardBackTransform(image.rectTransform, _cardSize, pos, rot, scale))
                    {
                        LayoutMutationCount++;
                    }
                }

                if (fanMaxX >= fanMinX)
                {
                    _lastFanMinX = fanMinX;
                    _lastFanMaxX = fanMaxX;
                    _lastFanBottomY = fanBottomY;
                }

                ApplyCardBackSiblings(activeCount, activeLiftSlot);
                SyncCountOverlayLayout(force: false);
                return;
            }

            IsDockedTopRight = false;
            _hasComputedZoneBounds = false;
            _currentAppliedScale = 1f;
            var availableWidth = _handRoot.rect.width > 0.1f
                ? _handRoot.rect.width * _handWidthFactor
                : Screen.width * _handWidthFactor;
            var baseY = -(_cardSize.y * 0.5f);
            var undockedActiveCount = Mathf.Min(_visibleCardCount, _cardBackImages.Length);
            var undockedLiftSlot = _liftAnimatingSlot >= 0 && _liftAnimatingSlot < undockedActiveCount && _liftProgress > 0f
                ? _liftAnimatingSlot
                : -1;
            var undockedEased = undockedLiftSlot >= 0 ? Mathf.SmoothStep(0f, 1f, _liftProgress) : 0f;
            var undockedMinX = float.PositiveInfinity;
            var undockedMaxX = float.NegativeInfinity;
            var undockedBottomY = float.PositiveInfinity;

            for (var i = 0; i < undockedActiveCount; i++)
            {
                var image = _cardBackImages[i];
                if (image == null)
                {
                    continue;
                }

                var layout = HandPresenterLayout.CalculateFanLayout(
                    _visibleCardCount,
                    i,
                    availableWidth,
                    _minSpacing,
                    _maxSpacing,
                    _maxRotationDegrees,
                    _arcDepth,
                    _edgeLift,
                    _minimumLargeHandScale);

                var pos = new Vector2(
                    layout.AnchoredPosition.x,
                    baseY - layout.AnchoredPosition.y);
                var scale = Vector3.one * layout.Scale;
                if (i == undockedLiftSlot)
                {
                    pos.y -= _intentLiftDistance * undockedEased;
                    scale *= Mathf.Lerp(1f, _intentLiftScale, undockedEased);
                }

                undockedMinX = Mathf.Min(undockedMinX, pos.x - _cardSize.x * 0.5f * layout.Scale);
                undockedMaxX = Mathf.Max(undockedMaxX, pos.x + _cardSize.x * 0.5f * layout.Scale);
                undockedBottomY = Mathf.Min(undockedBottomY, pos.y - _cardSize.y * 0.5f * layout.Scale);

                var rot = Quaternion.Euler(0f, 0f, -layout.RotationDegrees);
                if (ApplyCardBackTransform(image.rectTransform, _cardSize, pos, rot, scale))
                {
                    LayoutMutationCount++;
                }
            }

            if (undockedMaxX >= undockedMinX)
            {
                _lastFanMinX = undockedMinX;
                _lastFanMaxX = undockedMaxX;
                _lastFanBottomY = undockedBottomY;
            }

            ApplyCardBackSiblings(undockedActiveCount, undockedLiftSlot);
            SyncCountOverlayLayout(force: false);
        }
    }
}
