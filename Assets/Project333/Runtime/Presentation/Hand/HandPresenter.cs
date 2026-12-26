using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace Project333.Runtime.Presentation.Hand
{
    public sealed partial class HandPresenter : MonoBehaviour
    {
        private const int MinimumHandSlotCount = 10;

        [SerializeField] private Transform _handRoot;
        [SerializeField] private HandCardView[] _handCardViews = Array.Empty<HandCardView>();

        [Header("Curved Hand Layout")]
        [SerializeField] private Vector2 _cardSize = new Vector2(270f, 378f);
        [SerializeField] private float _bottomPadding = 18f;
        [SerializeField] private float _handBandHeight = 440f;
        [SerializeField, HideInInspector] [Range(0.45f, 1f)] private float _handWidthFactor = 0.8f;
        [SerializeField, HideInInspector] private float _minSpacing = 90f;
        [SerializeField, HideInInspector] private float _maxSpacing = 152f;
        [Tooltip("Horizontal center-to-center spacing for each hand count. Only screen overflow reduces it; card size is unchanged.")]
        [SerializeField] private HandCardCountSpacing _spacingByCardCount = new HandCardCountSpacing();
        [SerializeField] private float _maxRotationDegrees = 17f;
        [SerializeField] private float _arcHeight = 96f;
        [SerializeField] private float _edgeDrop = 34f;
        [SerializeField] private float _minimumLargeHandScale = 0.82f;
        [SerializeField] private float _selectedLift = 72f;
        [SerializeField] private float _selectedScaleMultiplier = 1.08f;
        [SerializeField] private int _canvasSortingOrder = 35;

        // Keep authoring values separate from the runtime layout pass. This prevents
        // editor materialization or play-mode initialization from replacing Inspector tuning.
        [SerializeField, HideInInspector] private bool _hasAuthoringLayoutSnapshot;
        [SerializeField, HideInInspector] private HandLayoutSettings _authoringLayoutSnapshot;

        private readonly List<VisibleHandCard> _visibleHandCards = new List<VisibleHandCard>(MinimumHandSlotCount);

        private readonly List<Vector2> _visibleHandPivots = new List<Vector2>(MinimumHandSlotCount);
        private readonly List<HandCardFanLayout> _layoutScratch = new List<HandCardFanLayout>(MinimumHandSlotCount);
        private readonly List<int> _siblingOrderScratch = new List<int>(MinimumHandSlotCount);
        private int[] _siblingRankScratch = new int[MinimumHandSlotCount];
        private HandCardTextView[] _handCardTextViews = Array.Empty<HandCardTextView>();
        internal int TextViewLookupCount { get; private set; }

        [SerializeField, HideInInspector] private Canvas _runtimeCanvas;
        [SerializeField, HideInInspector] private RectTransform _runtimeCanvasRect;
        [SerializeField, HideInInspector] private RectTransform _runtimeHandRoot;
        private bool _createdRuntimeCanvasAtRuntime;

        public HandCardView[] HandCardViews => _handCardViews;

        public BattleState PreviewBattleState { get; internal set; }

        public bool IsExpanded { get; private set; }

        private System.Func<bool> _tutorialCanExpand;
        public void ConfigureTutorialExpansion(System.Func<bool> canExpand) => _tutorialCanExpand = canExpand;
        public void SetExpanded(bool expanded)
        { if (!expanded || _tutorialCanExpand == null || _tutorialCanExpand()) IsExpanded = expanded; }

        private void Awake()
        {
            RestoreAuthoringLayout();
            RebuildCardRegistry();
        }

        private void OnValidate()
        {
#if UNITY_EDITOR
            if (UnityEngine.Application.isPlaying)
            {
                return;
            }

            CaptureAuthoringLayout();
#endif
        }

#if UNITY_EDITOR
        [ContextMenu("Materialize Missing Persistent Hand UI")]
        public void MaterializePersistentHandUiForEditor()
        {
            if (this == null || UnityEngine.Application.isPlaying)
            {
                return;
            }

            RebuildCardRegistry();
            EnsureRuntimeHandCanvas(allowCreationInEditMode: true);
            BindRuntimeVisualParents();

            EditorUtility.SetDirty(this);
            foreach (var handCardView in _handCardViews)
            {
                if (handCardView == null)
                {
                    continue;
                }

                var textView = handCardView.GetComponent<HandCardTextView>();
                if (textView != null)
                {
                    EditorUtility.SetDirty(textView);
                }
            }

            if (gameObject.scene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(gameObject.scene);
            }
        }
#endif

        private void CaptureAuthoringLayout()
        {
            _authoringLayoutSnapshot = new HandLayoutSettings(this);
            _hasAuthoringLayoutSnapshot = true;
        }

        private void RestoreAuthoringLayout()
        {
            if (!_hasAuthoringLayoutSnapshot)
            {
                return;
            }

            _authoringLayoutSnapshot.ApplyTo(this);
        }

        private void LateUpdate()
        {
            if (!UnityEngine.Application.isPlaying)
            {
                return;
            }

            EnsureCardRegistry();
            EnsureRuntimeHandCanvas();
            BindRuntimeVisualParents();
            ApplyCurvedLayout();
            TickCardDraws();
        }

        internal void CancelActiveDrags()
        {
            if (_handCardViews == null) return;
            for (var i = 0; i < _handCardViews.Length; i++)
            {
                GetCachedHandCardTextView(i)?.CancelActiveRuntimeDrag();
            }
        }

        private void OnDestroy()
        {
            CancelTemporaryReplicateExpiry();
            CancelSpellCardUses();
            CancelCardDraws();
            if (_createdRuntimeCanvasAtRuntime && _runtimeCanvas != null)
            {
                Destroy(_runtimeCanvas.gameObject);
            }
        }

        public void RebuildCardRegistry()
        {
            EnsureMinimumHandSlots();
            _handCardViews = CollectDirectChildHandCardViews(_handRoot);
            _handCardTextViews = new HandCardTextView[_handCardViews.Length];
            ConfigureHandCardViews(_handCardViews);
        }

        private HandCardTextView GetCachedHandCardTextView(int index)
        {
            if (_handCardViews == null || index < 0 || index >= _handCardViews.Length)
            {
                return null;
            }

            var handCardView = _handCardViews[index];
            if (handCardView == null)
            {
                return null;
            }

            if (_handCardTextViews == null || _handCardTextViews.Length != _handCardViews.Length)
            {
                _handCardTextViews = new HandCardTextView[_handCardViews.Length];
            }

            var cached = _handCardTextViews[index];
            if (cached != null && cached.gameObject == handCardView.gameObject)
            {
                return cached;
            }

            TextViewLookupCount++;
            cached = handCardView.GetComponent<HandCardTextView>();
            _handCardTextViews[index] = cached;
            return cached;
        }

        public void Present(HandState handState, int spellPower = 0)
        {
            EnsureCardRegistry();
            PresentTemporaryReplicateExpiry(handState);
            PresentSpellCardUses(handState);

            for (var i = 0; i < _handCardViews.Length; i++)
            {
                var handCardView = _handCardViews[i];
                if (handCardView == null)
                {
                    continue;
                }

                var handCard = handState != null && i < handState.Cards.Count
                    ? handState.Cards[i]
                    : null;
                handCardView.Present(
                    handCard?.CardId,
                    handCard?.RuntimeId,
                    handCard?.IsTemporaryReplicate == true,
                    spellPower);
            }

            if (!UnityEngine.Application.isPlaying)
            {
                return;
            }

            EnsureRuntimeHandCanvas();
            BindRuntimeVisualParents();
            PlanCardDraws(handState);
            ApplySpellUseSuppressionToViews();
            ApplyCurvedLayoutInternal(force: true);
            TickCardDraws();
        }

        private void EnsureCardRegistry()
        {
            if (_handRoot == null)
            {
                return;
            }

            if (_handCardViews.Length < MinimumHandSlotCount)
            {
                RebuildCardRegistry();
                return;
            }

            if (_handCardViews.Length == 0)
            {
                RebuildCardRegistry();
            }
        }

        private void EnsureMinimumHandSlots()
        {
            if (_handRoot == null)
            {
                return;
            }

            var missingSlotCount = MinimumHandSlotCount - _handRoot.childCount;
            for (var i = 0; i < missingSlotCount; i++)
            {
                CreateAutoHandSlot(_handRoot.childCount);
            }
        }

        private void CreateAutoHandSlot(int slotIndex)
        {
            var slotObject = new GameObject(
                $"Hand_{slotIndex:00}",
                typeof(RectTransform),
                typeof(HandCardView),
                typeof(HandCardTextView));

            var slotTransform = slotObject.GetComponent<RectTransform>();
            slotTransform.SetParent(_handRoot, false);
            slotTransform.anchorMin = new Vector2(0.5f, 0f);
            slotTransform.anchorMax = new Vector2(0.5f, 0f);
            slotTransform.pivot = new Vector2(0.5f, 0.5f);
            slotTransform.sizeDelta = _cardSize;
            slotTransform.anchoredPosition = Vector2.zero;
            slotTransform.localScale = Vector3.one;
        }

        private void EnsureRuntimeHandCanvas(bool allowCreationInEditMode = false)
        {
            AutoAssignRuntimeHandHierarchy();
            if (_runtimeCanvas != null && _runtimeHandRoot != null)
            {
                UpdateRuntimeHandRootRect();
                return;
            }

            if (!UnityEngine.Application.isPlaying && !allowCreationInEditMode)
            {
                return;
            }

            var canvasObject = new GameObject(
                "RuntimeHandCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));

            canvasObject.transform.SetParent(transform, false);
#if UNITY_EDITOR
            if (!UnityEngine.Application.isPlaying)
            {
                Undo.RegisterCreatedObjectUndo(canvasObject, "Create Runtime Hand UI");
            }
#endif
            _createdRuntimeCanvasAtRuntime = UnityEngine.Application.isPlaying;

            _runtimeCanvasRect = canvasObject.GetComponent<RectTransform>();
            _runtimeCanvas = canvasObject.GetComponent<Canvas>();
            var canvasScaler = canvasObject.GetComponent<CanvasScaler>();

            _runtimeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _runtimeCanvas.sortingOrder = _canvasSortingOrder;
            _runtimeCanvas.pixelPerfect = false;

            canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            canvasScaler.matchWidthOrHeight = 1f;

            _runtimeCanvasRect.anchorMin = Vector2.zero;
            _runtimeCanvasRect.anchorMax = Vector2.one;
            _runtimeCanvasRect.offsetMin = Vector2.zero;
            _runtimeCanvasRect.offsetMax = Vector2.zero;

            var safeAreaRoot = SafeAreaFitter.EnsureCanvasContentRoot(
                _runtimeCanvasRect,
                "RuntimeHandSafeArea");

            var handRootObject = new GameObject("RuntimeHandRoot", typeof(RectTransform));
            _runtimeHandRoot = handRootObject.GetComponent<RectTransform>();
            _runtimeHandRoot.SetParent(safeAreaRoot, false);

            UpdateRuntimeHandRootRect();
        }

        private void AutoAssignRuntimeHandHierarchy()
        {
            if (_runtimeCanvas == null)
            {
                foreach (var canvas in GetComponentsInChildren<Canvas>(includeInactive: true))
                {
                    if (canvas != null && canvas.name == "RuntimeHandCanvas")
                    {
                        _runtimeCanvas = canvas;
                        break;
                    }
                }
            }

            if (_runtimeCanvasRect == null && _runtimeCanvas != null)
            {
                _runtimeCanvasRect = _runtimeCanvas.transform as RectTransform;
            }

            if (_runtimeHandRoot == null && _runtimeCanvas != null)
            {
                _runtimeHandRoot = _runtimeCanvas.transform.Find("RuntimeHandSafeArea/RuntimeHandRoot") as RectTransform;
            }

        }

        private void UpdateRuntimeHandRootRect()
        {
            if (_runtimeHandRoot == null)
            {
                return;
            }

            var targetAnchorMin = new Vector2(0f, 0f);
            var targetAnchorMax = new Vector2(1f, 0f);
            var targetPivot = new Vector2(0.5f, 0f);
            var targetOffsetMin = new Vector2(0f, _bottomPadding);
            var targetOffsetMax = new Vector2(0f, _bottomPadding + _handBandHeight);

            if (_runtimeHandRoot.anchorMin != targetAnchorMin) _runtimeHandRoot.anchorMin = targetAnchorMin;
            if (_runtimeHandRoot.anchorMax != targetAnchorMax) _runtimeHandRoot.anchorMax = targetAnchorMax;
            if (_runtimeHandRoot.pivot != targetPivot) _runtimeHandRoot.pivot = targetPivot;
            if (_runtimeHandRoot.offsetMin != targetOffsetMin) _runtimeHandRoot.offsetMin = targetOffsetMin;
            if (_runtimeHandRoot.offsetMax != targetOffsetMax) _runtimeHandRoot.offsetMax = targetOffsetMax;
        }

        private void BindRuntimeVisualParents()
        {
            if (_runtimeHandRoot == null)
            {
                return;
            }

            for (var i = 0; i < _handCardViews.Length; i++)
            {
                var textView = GetCachedHandCardTextView(i);
                if (textView == null)
                {
                    continue;
                }

                textView.BindRuntimeHandRoot(_runtimeHandRoot);
                textView.SetHandInteractionOwner(this);
            }
        }

        // Capture once before the hand collapses; the return zone must not move
        // with the compact/expanded animation under the dragged pointer.
        internal bool TryGetDragReturnHorizontalBounds(out Vector2 bounds)
        {
            bounds = new Vector2(float.PositiveInfinity, float.NegativeInfinity);
            var corners = new Vector3[4];
            foreach (var card in _handCardViews)
            {
                if (card == null || !card.HasCard) continue;
                var artwork = card.GetComponent<HandCardTextView>()?.TutorialArtwork;
                if (artwork == null) continue;
                var canvas = _runtimeCanvas != null ? _runtimeCanvas : artwork.GetComponentInParent<Canvas>();
                var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                    ? canvas.worldCamera : null;
                artwork.rectTransform.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    var x = RectTransformUtility.WorldToScreenPoint(camera, corner).x;
                    bounds.x = Mathf.Min(bounds.x, x);
                    bounds.y = Mathf.Max(bounds.y, x);
                }
            }
            return bounds.x <= bounds.y;
        }

        private bool _hasCurvedLayoutCache;
        private int _cachedCurvedLayoutSignature;

        internal int CurvedLayoutComputeCount { get; private set; }

        private void ApplyCurvedLayout()
        {
            ApplyCurvedLayoutInternal(force: false);
        }

        private void ApplyCurvedLayoutInternal(bool force)
        {
            var availableWidth = ResolveAvailableWidth();
            var availableHeight = ResolveAvailableHeight();
            var signature = ComputeCurvedLayoutSignature(availableWidth, availableHeight);
            if (!force && _hasCurvedLayoutCache && signature == _cachedCurvedLayoutSignature)
            {
                return;
            }

            _hasCurvedLayoutCache = true;
            _cachedCurvedLayoutSignature = signature;
            CurvedLayoutComputeCount++;

            _visibleHandCards.Clear();
            _visibleHandPivots.Clear();

            for (var i = 0; i < _handCardViews.Length; i++)
            {
                var handCardView = _handCardViews[i];
                if (handCardView == null)
                {
                    continue;
                }

                var textView = GetCachedHandCardTextView(i);
                if (textView == null)
                {
                    continue;
                }

                if (!handCardView.HasCard)
                {
                    textView.ApplyRuntimeLayout(Vector2.zero, 0f, _cardSize, 0.92f, -1, false);
                    continue;
                }

                _visibleHandCards.Add(new VisibleHandCard(handCardView, textView));
                _visibleHandPivots.Add(textView.RuntimeLayoutPivot);
            }

            var visibleCount = _visibleHandCards.Count;
            if (visibleCount == 0)
            {
                return;
            }

            if (_spacingByCardCount == null) _spacingByCardCount = new HandCardCountSpacing();
            var spacing = _spacingByCardCount.GetSpacing(visibleCount);
            var selectedVisibleIndex = -1;
            var selectedCardAlwaysExpanded = false;

            for (var i = 0; i < visibleCount; i++)
            {
                var highlight = _visibleHandCards[i].View.HighlightState;
                if ((IsExpanded && highlight == BattleHighlightState.Selected) ||
                    highlight == BattleHighlightState.MulliganSelected)
                {
                    selectedVisibleIndex = i;
                    selectedCardAlwaysExpanded = highlight == BattleHighlightState.MulliganSelected;
                }
            }

            HandPresenterLayout.ComputeHandLayouts(
                _layoutScratch,
                visibleCount,
                IsExpanded,
                selectedVisibleIndex,
                selectedCardAlwaysExpanded,
                spacing,
                _cardSize,
                _visibleHandPivots,
                _maxRotationDegrees,
                _minimumLargeHandScale,
                _selectedLift,
                _selectedScaleMultiplier,
                availableWidth,
                availableHeight,
                _bottomPadding);

            PopulateSiblingRanks(_layoutScratch, selectedVisibleIndex);

            for (var i = 0; i < visibleCount; i++)
            {
                var visibleHandCard = _visibleHandCards[i];
                var layout = _layoutScratch[i];
                visibleHandCard.TextView.ApplyRuntimeLayout(
                    layout.AnchoredPosition,
                    layout.RotationDegrees,
                    _cardSize,
                    layout.Scale,
                    _siblingRankScratch[i],
                    true);
            }
        }

        private int ComputeCurvedLayoutSignature(float availableWidth, float availableHeight)
        {
            unchecked
            {
                var hash = 17;
                hash = hash * 31 + (IsExpanded ? 1 : 0);
                hash = hash * 31 + Mathf.RoundToInt(availableWidth * 2f);
                hash = hash * 31 + Mathf.RoundToInt(availableHeight * 2f);
                hash = hash * 31 + Mathf.RoundToInt(_cardSize.x * 2f);
                hash = hash * 31 + Mathf.RoundToInt(_cardSize.y * 2f);
                hash = hash * 31 + Mathf.RoundToInt(_bottomPadding * 2f);
                hash = hash * 31 + Mathf.RoundToInt(_selectedLift * 2f);
                hash = hash * 31 + Mathf.RoundToInt(_selectedScaleMultiplier * 100f);
                hash = hash * 31 + (_handCardViews != null ? _handCardViews.Length : 0);
                if (_handCardViews != null)
                {
                    for (var i = 0; i < _handCardViews.Length; i++)
                    {
                        var view = _handCardViews[i];
                        if (view == null || !view.HasCard)
                        {
                            hash = hash * 31;
                            continue;
                        }

                        hash = hash * 31 + 1;
                        hash = hash * 31 + (int)view.HighlightState;
                        hash = hash * 31 + (view.RuntimeId != null ? StringComparer.Ordinal.GetHashCode(view.RuntimeId) : 0);
                        var tv = GetCachedHandCardTextView(i);
                        if (tv != null)
                        {
                            var p = tv.RuntimeLayoutPivot;
                            hash = hash * 31 + Mathf.RoundToInt(p.x * 100f);
                            hash = hash * 31 + Mathf.RoundToInt(p.y * 100f);
                            hash = hash * 31 + (tv.IsPresentationSuppressed ? 1 : 0);
                            hash = hash * 31 + (tv.IsRuntimeDragActive ? 1 : 0);
                        }
                    }
                }
                return hash;
            }
        }

        private void PopulateSiblingRanks(IReadOnlyList<HandCardFanLayout> layouts, int selectedVisibleIndex)
        {
            var count = layouts.Count;
            _siblingOrderScratch.Clear();
            for (var i = 0; i < count; i++)
            {
                _siblingOrderScratch.Add(i);
            }

            // Allocation-free insertion sort matching HandPresenterLayout.GetSiblingOrderForFan exactly.
            for (var i = 1; i < count; i++)
            {
                var key = _siblingOrderScratch[i];
                var j = i - 1;
                while (j >= 0 && CompareFanSibling(_siblingOrderScratch[j], key, layouts, selectedVisibleIndex) > 0)
                {
                    _siblingOrderScratch[j + 1] = _siblingOrderScratch[j];
                    j--;
                }

                _siblingOrderScratch[j + 1] = key;
            }

            if (_siblingRankScratch.Length < count)
            {
                _siblingRankScratch = new int[count];
            }

            for (var i = 0; i < count; i++)
            {
                _siblingRankScratch[_siblingOrderScratch[i]] = i;
            }
        }

        private static int CompareFanSibling(
            int leftIndex,
            int rightIndex,
            IReadOnlyList<HandCardFanLayout> layouts,
            int selectedVisibleIndex)
        {
            var leftSelected = leftIndex == selectedVisibleIndex;
            var rightSelected = rightIndex == selectedVisibleIndex;
            if (leftSelected != rightSelected)
            {
                return leftSelected ? 1 : -1;
            }

            var normalizedCompare = layouts[leftIndex].NormalizedPosition.CompareTo(layouts[rightIndex].NormalizedPosition);
            if (normalizedCompare != 0)
            {
                return normalizedCompare;
            }

            return leftIndex.CompareTo(rightIndex);
        }

        private float ResolveAvailableWidth()
        {
            if (_runtimeHandRoot != null && _runtimeHandRoot.rect.width > 0.1f)
            {
                return _runtimeHandRoot.rect.width;
            }

            return _runtimeCanvas != null ? Screen.safeArea.width / Mathf.Max(0.001f, _runtimeCanvas.scaleFactor) : Screen.safeArea.width;
        }

        private float ResolveAvailableHeight()
        {
            if (_runtimeHandRoot != null && _runtimeHandRoot.parent is RectTransform safeParent && safeParent.rect.height > 0.1f)
            {
                return safeParent.rect.height;
            }

            if (_runtimeCanvasRect != null && _runtimeCanvasRect.rect.height > 0.1f)
            {
                return _runtimeCanvasRect.rect.height;
            }

            return _runtimeCanvas != null ? Screen.safeArea.height / Mathf.Max(0.001f, _runtimeCanvas.scaleFactor) : Screen.safeArea.height;
        }

        private static HandCardView[] CollectDirectChildHandCardViews(Transform root)
        {
            if (root == null)
            {
                return Array.Empty<HandCardView>();
            }

            var handCardViews = new HandCardView[root.childCount];
            for (var i = 0; i < root.childCount; i++)
            {
                handCardViews[i] = root.GetChild(i).GetComponent<HandCardView>();
            }

            return handCardViews;
        }

        private static void ConfigureHandCardViews(HandCardView[] handCardViews)
        {
            for (var i = 0; i < handCardViews.Length; i++)
            {
                var handCardView = handCardViews[i];
                if (handCardView == null)
                {
                    continue;
                }

                handCardView.Configure(i);
                var textView = handCardView.GetComponent<HandCardTextView>();
                if (textView != null)
                {
                    textView.EnsureEditableRuntimeStatOverlayTemplate();
                }
            }
        }

        private readonly struct VisibleHandCard
        {
            public VisibleHandCard(HandCardView view, HandCardTextView textView)
            {
                View = view;
                TextView = textView;
            }

            public HandCardView View { get; }

            public HandCardTextView TextView { get; }
        }

        [Serializable]
        private struct HandLayoutSettings
        {
            public Vector2 CardSize;
            public float BottomPadding;
            public float HandBandHeight;
            public float HandWidthFactor;
            public float MinSpacing;
            public float MaxSpacing;
            public HandCardCountSpacing SpacingByCardCount;
            public float MaxRotationDegrees;
            public float ArcHeight;
            public float EdgeDrop;
            public float MinimumLargeHandScale;
            public float SelectedLift;
            public float SelectedScaleMultiplier;
            public int CanvasSortingOrder;

            public HandLayoutSettings(HandPresenter presenter)
            {
                CardSize = presenter._cardSize;
                BottomPadding = presenter._bottomPadding;
                HandBandHeight = presenter._handBandHeight;
                HandWidthFactor = presenter._handWidthFactor;
                MinSpacing = presenter._minSpacing;
                MaxSpacing = presenter._maxSpacing;
                SpacingByCardCount = presenter._spacingByCardCount?.Copy();
                MaxRotationDegrees = presenter._maxRotationDegrees;
                ArcHeight = presenter._arcHeight;
                EdgeDrop = presenter._edgeDrop;
                MinimumLargeHandScale = presenter._minimumLargeHandScale;
                SelectedLift = presenter._selectedLift;
                SelectedScaleMultiplier = presenter._selectedScaleMultiplier;
                CanvasSortingOrder = presenter._canvasSortingOrder;
            }

            public void ApplyTo(HandPresenter presenter)
            {
                presenter._cardSize = CardSize;
                presenter._bottomPadding = BottomPadding;
                presenter._handBandHeight = HandBandHeight;
                presenter._handWidthFactor = HandWidthFactor;
                presenter._minSpacing = MinSpacing;
                presenter._maxSpacing = MaxSpacing;
                // Older serialized snapshots predate the count settings. Retain
                // the field initializer (or newly edited values) when absent.
                if (SpacingByCardCount != null) presenter._spacingByCardCount = SpacingByCardCount.Copy();
                presenter._maxRotationDegrees = MaxRotationDegrees;
                presenter._arcHeight = ArcHeight;
                presenter._edgeDrop = EdgeDrop;
                presenter._minimumLargeHandScale = MinimumLargeHandScale;
                presenter._selectedLift = SelectedLift;
                presenter._selectedScaleMultiplier = SelectedScaleMultiplier;
                presenter._canvasSortingOrder = CanvasSortingOrder;
            }
        }
    }
}
