using System;
using System.Collections.Generic;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Hand;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace Project333.Runtime.Presentation.Battle
{
    public sealed class BattlePlayerInputController : MonoBehaviour
    {
        private Button _activeEffectButton;
        private TileView _activeEffectTile;
        private string _activeEffectRuntimeId = string.Empty;
        private bool _isActiveEffectTargetSelectionMode;
        private TileCoord _pendingActiveEffectSourceCoord;
        private string _pendingActiveEffectRuntimeId = string.Empty;

        public bool IsActiveEffectTargetSelectionMode => _isActiveEffectTargetSelectionMode;

        private const string RobotFusionSelectionCanvasName = "RobotFusionSelectionCanvas";
        public const string ActiveEffectButtonFrameResourcePath = "Project333/UI/PixelEndTurnButton";
        public static readonly Vector2 DefaultActiveEffectButtonSize = new Vector2(125f, 100f);
        public const float DefaultActiveEffectButtonSizeMultiplier = 1.5f;
        private static readonly string[] KoreanFontCandidates =
        {
            "Noto Sans CJK KR",
            "Noto Sans KR",
            "Malgun Gothic",
            "Apple SD Gothic Neo",
        };
        private static Font s_robotFusionKoreanFont;

        [SerializeField] private BattleBootstrapper _battleBootstrapper;
        [SerializeField] private BoardPresenter _boardPresenter;
        [SerializeField] private HandPresenter _handPresenter;
        [SerializeField] private string _selectedCardId;
        [SerializeField] private string _selectedHandCardRuntimeId;
        [SerializeField] private int _selectedSlotIndex = -1;
        [SerializeField] private bool _hasSelectedUnit;
        [SerializeField] private int _selectedUnitColumn;
        [SerializeField] private int _selectedUnitRow;
        [SerializeField] private float _selfCastDragReleaseThreshold = 140f;
        // 2026-11-30: the Active button looked small at the END button's size; scale it up (tunable in the Inspector).
        [SerializeField, Min(0.1f)] private float _activeEffectButtonSizeMultiplier = DefaultActiveEffectButtonSizeMultiplier;
        [SerializeField, Min(0f)] private float _backgroundDeselectMaxPointerTravel = 18f;
        [TextArea(2, 6)]
        [SerializeField] private string _interactionStatus = "Select a hand card.";
        [SerializeField, HideInInspector] private CanvasGroup _robotFusionSelectionCanvasGroup;
        [SerializeField, HideInInspector] private Button _robotFusionConfirmButton;
        [SerializeField, HideInInspector] private Text _robotFusionConfirmButtonText;
        private readonly TargetingService _targetingService = new TargetingService();
        private readonly List<RaycastResult> _backgroundDeselectRaycastResults = new List<RaycastResult>();
        private readonly List<TileCoord> _selectedRobotFusionCoords = new List<TileCoord>();
        private bool _isDraggingCard;
        private string _draggedCardId = string.Empty;
        private string _draggedHandCardRuntimeId = string.Empty;
        private int _draggedSlotIndex = -1;
        private Vector2 _dragStartScreenPosition;
        private Vector2 _dragCurrentScreenPosition;
        private TileView _dragHoveredTileView;
        private bool _handWasExpandedBeforeDrag;
        private bool _dragHasLeftHand;
        private bool _dragReturnedToHand;
        private bool _isSubmittingHandCardDrop;
        private bool _hasDragReturnHorizontalBounds;
        private Vector2 _dragReturnHorizontalBounds;
        private bool _isTrackingBackgroundDeselectPointer;
        private int _backgroundDeselectPointerId;
        private Vector2 _backgroundDeselectPointerStartPosition;
        private bool _backgroundDeselectPointerMovedTooFar;
        private bool _backgroundDeselectPointerStartedOverPreservingTarget;
        private bool _isRobotFusionSelectionMode;
        private string _pendingRobotFusionCardId = string.Empty;

        public string SelectedCardId => _selectedCardId;

        public string SelectedHandCardRuntimeId => _selectedHandCardRuntimeId;

        public int SelectedSlotIndex => _selectedSlotIndex;

        public bool HasSelectedUnit => _hasSelectedUnit;

        public TileCoord SelectedUnitCoord => new TileCoord(_selectedUnitColumn, _selectedUnitRow);

        public string InteractionStatus => _interactionStatus;

        public bool IsRobotFusionSelectionMode => _isRobotFusionSelectionMode;

        public IReadOnlyList<TileCoord> SelectedRobotFusionCoords => _selectedRobotFusionCoords;

        private void Start()
        {
            EnsureRobotFusionSelectionUi();
            RebindViews();
        }

        private void Update()
        {
            SyncRobotFusionSelectionState();
            RefreshActiveEffectButton();
            UpdateBackgroundDeselectInput();
        }

        private void LateUpdate()
        {
            ApplyQueuedHandCollapse();
            RefreshHighlights();
            RefreshActiveDragAttackArrow();
        }

        private void OnDestroy()
        {
            if (_activeEffectButton != null)
            {
                _activeEffectButton.onClick.RemoveListener(ActivateSelectedEffect);
                if (UnityEngine.Application.isPlaying) Destroy(_activeEffectButton.gameObject);
                else DestroyImmediate(_activeEffectButton.gameObject);
            }
            if (_dragAttackArrowView != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(_dragAttackArrowView.gameObject);
                else DestroyImmediate(_dragAttackArrowView.gameObject);
                _dragAttackArrowView = null;
            }
            if (_robotFusionConfirmButton != null)
            {
                _robotFusionConfirmButton.onClick.RemoveListener(ConfirmRobotFusionSelection);
            }

            UnbindViews();
        }

        [ContextMenu("Rebind Views")]
        public void RebindViews()
        {
            UnbindViews();

            if (_handPresenter != null)
            {
                foreach (var handCardView in _handPresenter.HandCardViews)
                {
                    if (handCardView == null)
                    {
                        continue;
                    }

                    handCardView.Clicked += HandleHandCardClicked;
                    handCardView.DragStarted += HandleHandCardDragStarted;
                    handCardView.Dragged += HandleHandCardDragged;
                    handCardView.DragEnded += HandleHandCardDragEnded;
                    handCardView.DragCancelled += HandleHandCardDragCancelled;
                }
            }

            if (_boardPresenter != null)
            {
                foreach (var tileView in _boardPresenter.PlayerTileViews)
                {
                    if (tileView == null)
                    {
                        continue;
                    }

                    tileView.Clicked += HandleTileClicked;
                    tileView.DragStarted += HandleTileDragStarted;
                    tileView.Dragged += HandleTileDragged;
                    tileView.DragEnded += HandleTileDragEnded;
                    tileView.DragCancelled += HandleTileDragCancelled;
                }

                foreach (var tileView in _boardPresenter.AITileViews)
                {
                    if (tileView == null)
                    {
                        continue;
                    }

                    tileView.Clicked += HandleTileClicked;
                }
            }
        }

        public void ClearSelection()
        {
            HideActiveEffectButton();
            ClearCardSelection();
            ClearUnitSelection();
            ClearHandCardDragState();
            _interactionStatus = "Selection cleared.";
        }

        [ContextMenu("Refresh Highlights")]
        public void RefreshHighlights()
        {
            ClearAllHighlights();

            var battleState = _battleBootstrapper?.CurrentBattleState;
            if (battleState == null)
            {
                HighlightSelectedHandCard();
                return;
            }

            var isMulliganPhase = battleState.Phase == PhaseType.Mulligan;
            if (isMulliganPhase)
            {
                ClearActiveEffectTargetSelection();
                ExitRobotFusionSelectionMode();
                ClearCardSelection();
                ClearUnitSelection();
                ClearHandCardDragState();
                return;
            }

            // Inspection stays available while commands are locked; destination hints do not.
            if (_battleBootstrapper.IsBusy || battleState.Phase != PhaseType.Main ||
                battleState.ActivePlayerId != PlayerId.Player)
            {
                ClearActiveEffectTargetSelection();
                HighlightSelectedHandCard();
                return;
            }

            if (_isActiveEffectTargetSelectionMode)
            {
                var sourceOccupant = battleState.PlayerBoard?.GetOccupant(_pendingActiveEffectSourceCoord);
                if (sourceOccupant == null ||
                    sourceOccupant.RuntimeId != _pendingActiveEffectRuntimeId ||
                    !ActiveEffectService.CanActivate(battleState, PlayerId.Player, _pendingActiveEffectSourceCoord))
                {
                    ClearActiveEffectTargetSelection();
                }
                else
                {
                    HighlightActiveEffectTargets(battleState);
                    return;
                }
            }

            if (_isRobotFusionSelectionMode)
            {
                HighlightRobotFusionTargets(battleState);
                UpdateRobotFusionSelectionUi();
                return;
            }

            HighlightPlayableHandCards(battleState);
            HighlightSelectedHandCard();

            if (_isDraggingCard)
            {
                HighlightDragHoverTarget();
                return;
            }

            if (_isDraggingUnitAttack)
            {
                HighlightDragAttackTargets(battleState);
                return;
            }

            if (_hasSelectedUnit)
            {
                HighlightSelectedUnit(battleState);
                return;
            }

            if (!string.IsNullOrWhiteSpace(_selectedCardId))
            {
                HighlightCardTargets(battleState);
            }
        }

        private void HighlightPlayableHandCards(BattleState battleState)
        {
            if (_handPresenter == null ||
                _battleBootstrapper == null ||
                battleState == null ||
                battleState.Phase != PhaseType.Main ||
                battleState.ActivePlayerId != PlayerId.Player)
            {
                return;
            }

            foreach (var handCardView in _handPresenter.HandCardViews)
            {
                if (handCardView == null || !handCardView.HasCard || string.IsNullOrWhiteSpace(handCardView.CardId))
                {
                    continue;
                }

                if (!_battleBootstrapper.TryGetCardDefinition(handCardView.CardId, out var definition) || definition == null)
                {
                    continue;
                }

                if (battleState.Player.Resources.CanAfford(definition.Cost) &&
                    IsCardBoardConditionMet(battleState, definition))
                {
                    handCardView.SetHighlight(BattleHighlightState.Playable);
                }
            }
        }

        private void UnbindViews()
        {
            if (_handPresenter != null)
            {
                foreach (var handCardView in _handPresenter.HandCardViews)
                {
                    if (handCardView == null)
                    {
                        continue;
                    }

                    handCardView.Clicked -= HandleHandCardClicked;
                    handCardView.DragStarted -= HandleHandCardDragStarted;
                    handCardView.Dragged -= HandleHandCardDragged;
                    handCardView.DragEnded -= HandleHandCardDragEnded;
                    handCardView.DragCancelled -= HandleHandCardDragCancelled;
                }
            }

            if (_boardPresenter != null)
            {
                foreach (var tileView in _boardPresenter.PlayerTileViews)
                {
                    if (tileView == null)
                    {
                        continue;
                    }

                    tileView.Clicked -= HandleTileClicked;
                    tileView.DragStarted -= HandleTileDragStarted;
                    tileView.Dragged -= HandleTileDragged;
                    tileView.DragEnded -= HandleTileDragEnded;
                    tileView.DragCancelled -= HandleTileDragCancelled;
                }

                foreach (var tileView in _boardPresenter.AITileViews)
                {
                    if (tileView == null)
                    {
                        continue;
                    }

                    tileView.Clicked -= HandleTileClicked;
                }
            }
        }

        private bool _backgroundPointerStartedOverHandPreservingTarget;
        private bool _collapseHandAfterClick;

        private static bool IsHandPointerTarget(GameObject target) => target != null &&
            (target.GetComponentInParent<HandCardView>() != null ||
             target.GetComponentInParent<HandCardRuntimeDragRelay>() != null);

        private static bool IsHandExpansionPreservingTarget(GameObject target)
        {
            if (target == null) return false;
            if (IsHandPointerTarget(target) || target.GetComponentInParent<PreserveExpandedHand>(true) != null)
                return true;

            // Tile interaction surfaces can live outside the TileView hierarchy.
            var relay = target.GetComponentInParent<TileLongPressRelay>();
            var tile = relay != null ? relay.TileView : target.GetComponentInParent<TileView>();
            return tile != null;
        }

        private void ApplyQueuedHandCollapse()
        {
            if (!_collapseHandAfterClick) return;
            _collapseHandAfterClick = false;
            _handPresenter?.SetExpanded(false);
            ClearCardSelection();
        }

        private void HandleHandCardClicked(HandCardView handCardView)
        {
            if (_battleBootstrapper != null && !_battleBootstrapper.TutorialHandInputAllowed(handCardView?.CardId)) return;
            if (handCardView == null)
            {
                return;
            }

            // Inspection is local UI only; drag and gameplay commands keep their busy/turn guards.

            if (!handCardView.HasCard || string.IsNullOrWhiteSpace(handCardView.CardId))
            {
                ClearCardSelection();
                ClearUnitSelection();
                _interactionStatus = "Selected hand slot is empty.";
                return;
            }

            var battleState = _battleBootstrapper?.CurrentBattleState;
            if (battleState?.Phase == PhaseType.Mulligan)
            {
                _interactionStatus = "화면 중앙의 멀리건 카드에서 교체 대상을 선택하세요.";
                return;
            }

            if (_handPresenter != null && !_handPresenter.IsExpanded)
            {
                _handPresenter.SetExpanded(true);
                ClearCardSelection();
                _battleBootstrapper?.TutorialHandInputCompleted(_handPresenter.IsExpanded, null);
                return;
            }

            if (_selectedSlotIndex == handCardView.SlotIndex &&
                _selectedCardId == handCardView.CardId &&
                _selectedHandCardRuntimeId == handCardView.RuntimeId)
            {
                ClearCardSelection();
                _interactionStatus = $"Cancelled hand card selection from slot {handCardView.SlotIndex}.";
                return;
            }

            SetCardSelection(handCardView.CardId, handCardView.RuntimeId, handCardView.SlotIndex);
            _battleBootstrapper?.TutorialHandInputCompleted(true, _selectedCardId);
            _interactionStatus = BuildSelectionMessage(_selectedCardId, _selectedSlotIndex);
        }

        private void UpdateBackgroundDeselectInput()
        {
            if (UnityEngine.Input.touchCount > 0)
            {
                UpdateTouchBackgroundDeselectInput();
                return;
            }

            const int mousePointerId = -1;
            var mousePosition = (Vector2)UnityEngine.Input.mousePosition;
            if (UnityEngine.Input.GetMouseButtonDown(0))
            {
                BeginBackgroundDeselectPointer(mousePointerId, mousePosition);
            }

            if (UnityEngine.Input.GetMouseButton(0))
            {
                UpdateBackgroundDeselectPointer(mousePointerId, mousePosition);
            }

            if (UnityEngine.Input.GetMouseButtonUp(0))
            {
                EndBackgroundDeselectPointer(mousePointerId, mousePosition);
            }
        }

        private void UpdateTouchBackgroundDeselectInput()
        {
            for (var touchIndex = 0; touchIndex < UnityEngine.Input.touchCount; touchIndex++)
            {
                var touch = UnityEngine.Input.GetTouch(touchIndex);
                switch (touch.phase)
                {
                    case TouchPhase.Began:
                        if (!_isTrackingBackgroundDeselectPointer)
                        {
                            BeginBackgroundDeselectPointer(touch.fingerId, touch.position);
                        }

                        break;

                    case TouchPhase.Moved:
                    case TouchPhase.Stationary:
                        UpdateBackgroundDeselectPointer(touch.fingerId, touch.position);
                        break;

                    case TouchPhase.Ended:
                        EndBackgroundDeselectPointer(touch.fingerId, touch.position);
                        break;

                    case TouchPhase.Canceled:
                        if (_isTrackingBackgroundDeselectPointer && _backgroundDeselectPointerId == touch.fingerId)
                        {
                            ResetBackgroundDeselectPointer();
                        }

                        break;
                }
            }
        }

        private void BeginBackgroundDeselectPointer(int pointerId, Vector2 screenPosition)
        {
            _isTrackingBackgroundDeselectPointer = true;
            _backgroundDeselectPointerId = pointerId;
            _backgroundDeselectPointerStartPosition = screenPosition;
            _backgroundDeselectPointerMovedTooFar = false;
            var pointerTarget = ResolveTopScreenTarget(screenPosition);
            _backgroundPointerStartedOverHandPreservingTarget = IsHandExpansionPreservingTarget(pointerTarget);
            _backgroundDeselectPointerStartedOverPreservingTarget = IsSelectionPreservingPointerTarget(pointerTarget);
        }

        private void UpdateBackgroundDeselectPointer(int pointerId, Vector2 screenPosition)
        {
            if (!_isTrackingBackgroundDeselectPointer || _backgroundDeselectPointerId != pointerId)
            {
                return;
            }

            var maxTravel = Mathf.Max(0f, _backgroundDeselectMaxPointerTravel);
            if ((screenPosition - _backgroundDeselectPointerStartPosition).sqrMagnitude > maxTravel * maxTravel)
            {
                _backgroundDeselectPointerMovedTooFar = true;
            }
        }

        private void EndBackgroundDeselectPointer(int pointerId, Vector2 screenPosition)
        {
            if (!_isTrackingBackgroundDeselectPointer || _backgroundDeselectPointerId != pointerId)
            {
                return;
            }

            UpdateBackgroundDeselectPointer(pointerId, screenPosition);
            var shouldTryDeselect = !_backgroundDeselectPointerMovedTooFar &&
                                    !_backgroundDeselectPointerStartedOverPreservingTarget &&
                                    !_isDraggingCard;
            if (!_backgroundDeselectPointerMovedTooFar && !_backgroundPointerStartedOverHandPreservingTarget &&
                !_isDraggingCard && !IsHandExpansionPreservingTarget(ResolveTopScreenTarget(screenPosition)))
                _collapseHandAfterClick = true;
            ResetBackgroundDeselectPointer();

            if (shouldTryDeselect)
            {
                TryClearCardSelectionFromPointerTarget(ResolveTopScreenTarget(screenPosition));
            }
        }

        private void ResetBackgroundDeselectPointer()
        {
            _isTrackingBackgroundDeselectPointer = false;
            _backgroundDeselectPointerId = 0;
            _backgroundDeselectPointerStartPosition = Vector2.zero;
            _backgroundDeselectPointerMovedTooFar = false;
            _backgroundDeselectPointerStartedOverPreservingTarget = false;
            _backgroundPointerStartedOverHandPreservingTarget = false;
        }

        private bool IsSelectionPreservingScreenTarget(Vector2 screenPosition)
        {
            return IsSelectionPreservingPointerTarget(ResolveTopScreenTarget(screenPosition));
        }

        private GameObject ResolveTopScreenTarget(Vector2 screenPosition)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return null;
            }

            var pointerEventData = new PointerEventData(eventSystem)
            {
                position = screenPosition,
            };

            _backgroundDeselectRaycastResults.Clear();
            eventSystem.RaycastAll(pointerEventData, _backgroundDeselectRaycastResults);
            var topTarget = _backgroundDeselectRaycastResults.Count > 0
                ? _backgroundDeselectRaycastResults[0].gameObject
                : null;
            _backgroundDeselectRaycastResults.Clear();
            return topTarget;
        }

        private void TryClearCardSelectionFromPointerTarget(GameObject pointerTarget)
        {
            if (string.IsNullOrWhiteSpace(_selectedCardId) || IsSelectionPreservingPointerTarget(pointerTarget))
            {
                return;
            }

            ClearCardSelection();
            _interactionStatus = "Hand card selection cleared.";
        }

        private static bool IsSelectionPreservingPointerTarget(GameObject pointerTarget)
        {
            return pointerTarget != null &&
                   (pointerTarget.GetComponentInParent<Button>() != null ||
                    pointerTarget.GetComponentInParent<HandCardView>() != null ||
                    pointerTarget.GetComponentInParent<TileView>() != null ||
                    pointerTarget.GetComponentInParent<TileTextView>() != null ||
                    pointerTarget.GetComponentInParent<TileLongPressRelay>() != null);
        }

        private void HandleHandCardDragStarted(HandCardView handCardView, Vector2 screenPosition)
        {
            if (_battleBootstrapper != null && !_battleBootstrapper.TutorialHandInputAllowed(handCardView?.CardId)) return;
            if (handCardView == null || !handCardView.HasCard || string.IsNullOrWhiteSpace(handCardView.CardId))
            {
                return;
            }

            if (_battleBootstrapper?.CurrentBattleState?.Phase == PhaseType.Mulligan)
            {
                _interactionStatus = "멀리건에서는 카드를 클릭해 교체 대상을 선택하세요.";
                return;
            }

            if (_battleBootstrapper != null && _battleBootstrapper.IsBusy)
            {
                _interactionStatus = "Animations are still resolving.";
                return;
            }

            if (_handPresenter != null && !_handPresenter.IsExpanded)
            { _handPresenter.SetExpanded(true); _battleBootstrapper?.TutorialHandInputCompleted(_handPresenter.IsExpanded, null); return; }
            SetCardSelection(handCardView.CardId, handCardView.RuntimeId, handCardView.SlotIndex);
            _battleBootstrapper?.TutorialHandInputCompleted(true, _selectedCardId);
            _isDraggingCard = true;
            _draggedCardId = handCardView.CardId;
            _draggedHandCardRuntimeId = handCardView.RuntimeId;
            _draggedSlotIndex = handCardView.SlotIndex;
            _dragStartScreenPosition = screenPosition;
            _dragCurrentScreenPosition = screenPosition;
            _dragHoveredTileView = null;
            _handWasExpandedBeforeDrag = _handPresenter != null && _handPresenter.IsExpanded;
            _dragHasLeftHand = false;
            _dragReturnedToHand = false;
            _hasDragReturnHorizontalBounds = _handPresenter != null &&
                _handPresenter.TryGetDragReturnHorizontalBounds(out _dragReturnHorizontalBounds);
            _handPresenter?.SetExpanded(false);
            _interactionStatus = BuildDragMessage(handCardView.CardId);
        }

        private void HandleHandCardDragged(HandCardView handCardView, Vector2 screenPosition)
        {
            if (!_isDraggingCard ||
                handCardView == null ||
                handCardView.CardId != _draggedCardId ||
                handCardView.RuntimeId != _draggedHandCardRuntimeId ||
                handCardView.SlotIndex != _draggedSlotIndex)
            {
                return;
            }

            _dragCurrentScreenPosition = screenPosition;
            _dragHoveredTileView = ResolveLegalDragHoverTile(screenPosition);
            UpdateDraggedHandExpansion(screenPosition);
        }

        private void UpdateDraggedHandExpansion(Vector2 screenPosition)
        {
            if (!_handWasExpandedBeforeDrag || _handPresenter == null) return;
            var travelUp = screenPosition.y - _dragStartScreenPosition.y;
            var withinHandWidth = !_hasDragReturnHorizontalBounds ||
                (screenPosition.x >= _dragReturnHorizontalBounds.x && screenPosition.x <= _dragReturnHorizontalBounds.y);
            var leaveDistance = Mathf.Max(1f, _selfCastDragReleaseThreshold);
            if (travelUp >= leaveDistance || !withinHandWidth)
            {
                _dragHasLeftHand = true;
                _dragReturnedToHand = false;
                _handPresenter.SetExpanded(false);
            }
            else if (_dragHasLeftHand && travelUp <= leaveDistance * 0.5f)
            {
                // Separate return/leave thresholds prevent flicker near the boundary.
                _dragReturnedToHand = true;
                _handPresenter.SetExpanded(true);
            }
            if (_dragReturnedToHand) _dragHoveredTileView = null;
        }

        private void HandleHandCardDragCancelled(HandCardView handCardView)
        {
            if (!_isDraggingCard || handCardView == null || handCardView.SlotIndex != _draggedSlotIndex) return;
            if (_selectedSlotIndex == _draggedSlotIndex &&
                _selectedHandCardRuntimeId == _draggedHandCardRuntimeId)
                ClearCardSelection();
            ClearHandCardDragState();
            RefreshHighlights();
        }

        private void HandleHandCardDragEnded(HandCardView handCardView, Vector2 screenPosition)
        {
            if (!_isDraggingCard ||
                handCardView == null ||
                handCardView.CardId != _draggedCardId ||
                handCardView.RuntimeId != _draggedHandCardRuntimeId ||
                handCardView.SlotIndex != _draggedSlotIndex)
            {
                return;
            }

            _dragCurrentScreenPosition = screenPosition;
            var restoreExpandedHand = _handWasExpandedBeforeDrag;
            var usedCard = false;
            _isSubmittingHandCardDrop = true;

            try
            {
                UpdateDraggedHandExpansion(screenPosition);
                if (_dragReturnedToHand)
                {
                    ClearCardSelection();
                    _interactionStatus = string.Empty;
                    return;
                }
                var cardId = _draggedCardId;
                var battleState = _battleBootstrapper?.CurrentBattleState;
                var hoveredTileView = ResolveLegalDragHoverTile(screenPosition);
                var dragReleasedUpwardEnough = screenPosition.y - _dragStartScreenPosition.y >= _selfCastDragReleaseThreshold;

                if (hoveredTileView != null && CanCardUseOnTile(battleState, cardId, hoveredTileView))
                {
                    var resolvedTargetCoord = ResolveCardTargetCoord(cardId, hoveredTileView);
                    usedCard = _battleBootstrapper.TryUsePlayerCardOnTile(
                        cardId,
                        _draggedHandCardRuntimeId,
                        hoveredTileView.OwnerId,
                        resolvedTargetCoord,
                        out var message);
                    _interactionStatus = message;
                    ClearCardSelection();
                    return;
                }

                if (dragReleasedUpwardEnough && CanCardCastWithoutTarget(battleState, cardId))
                {
                    var beganRobotFusion = IsRobotFusionCard(battleState, cardId);
                    if (beganRobotFusion)
                    {
                        usedCard = _battleBootstrapper.TryBeginPlayerRobotFusion(
                            cardId,
                            _draggedHandCardRuntimeId,
                            out var message);
                        _interactionStatus = message;
                    }
                    else
                    {
                        usedCard = _battleBootstrapper.TryCastPlayerPersistentSpell(
                            cardId,
                            _draggedHandCardRuntimeId,
                            out var message);
                        _interactionStatus = message;
                    }

                    ClearCardSelection();
                    return;
                }

                ClearCardSelection();
                if (ShouldShowCardUseFailureToast(battleState, cardId))
                {
                    _interactionStatus = BuildCardDragFailureMessage(battleState, cardId, dragReleasedUpwardEnough);
                    _battleBootstrapper?.ShowCommandErrorToast(_interactionStatus);
                    return;
                }

                _interactionStatus = string.Empty;
            }
            finally
            {
                _isSubmittingHandCardDrop = false;
                // A successful synchronous refresh may already cancel/rebind the
                // source view. Keep the original expansion intent in this scope.
                _handWasExpandedBeforeDrag = false;
                ClearHandCardDragState();
                if (restoreExpandedHand) _handPresenter?.SetExpanded(!usedCard);
            }
        }

        private void HideActiveEffectButton()
        {
            _activeEffectTile = null;
            _activeEffectRuntimeId = string.Empty;
            if (_activeEffectButton != null) _activeEffectButton.gameObject.SetActive(false);
        }

        private void ShowActiveEffectButton(TileView tile)
        {
            HideActiveEffectButton();
            ClearUnitSelection();
            _activeEffectTile = tile;
            _activeEffectRuntimeId = _battleBootstrapper.CurrentBattleState.PlayerBoard.GetOccupant(tile.Coord).RuntimeId;
            if (_activeEffectButton == null)
            {
                var go = new GameObject("ActiveEffectButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Canvas), typeof(GraphicRaycaster));
                _activeEffectButton = go.GetComponent<Button>();
                var background = go.GetComponent<Image>();
                // Same gold/teal pixel frame as the end turn button, without its baked "END" caption.
                var frame = Resources.Load<Sprite>(ActiveEffectButtonFrameResourcePath);
                if (frame != null)
                {
                    background.sprite = frame;
                    background.type = Image.Type.Simple;
                    background.preserveAspect = true;
                    background.color = Color.white;
                }
                else
                {
                    background.color = new Color(0.12f, 0.35f, 0.55f, 0.98f);
                }
                _activeEffectButton.targetGraphic = background;
                _activeEffectButton.onClick.AddListener(ActivateSelectedEffect);
                var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
                labelObject.transform.SetParent(go.transform, false);
                var labelRect = labelObject.GetComponent<RectTransform>();
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(10f, 8f);
                labelRect.offsetMax = new Vector2(-10f, -8f);
                var label = labelObject.GetComponent<Text>();
                label.text = "액티브";
                label.font = _robotFusionConfirmButtonText != null && _robotFusionConfirmButtonText.font != null
                    ? _robotFusionConfirmButtonText.font : ResolveRobotFusionKoreanFont();
                label.fontStyle = FontStyle.Bold;
                label.fontSize = 26;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 12;
                label.resizeTextMaxSize = 28;
                label.alignment = TextAnchor.MiddleCenter;
                label.color = Color.white;
                label.raycastTarget = false;
            }
            var rect = (RectTransform)_activeEffectButton.transform;
            var anchor = tile.GetComponent<TileTextView>()?.ActiveEffectButtonAnchor;
            var targetParent = anchor != null ? anchor : tile.transform as RectTransform;
            rect.SetParent(targetParent != null ? (Transform)targetParent : tile.transform, false);
            rect.SetAsLastSibling();
            var buttonCanvas = _activeEffectButton.GetComponent<Canvas>();
            buttonCanvas.overrideSorting = true;
            buttonCanvas.sortingOrder = 400; // Above occupants, below effects and previews.
            rect.anchorMin = new Vector2(0.5f, 0.25f);
            rect.anchorMax = new Vector2(0.5f, 0.25f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = ResolveActiveEffectButtonSize(targetParent) * Mathf.Max(0.1f, _activeEffectButtonSizeMultiplier);
            _activeEffectButton.gameObject.SetActive(true);
            RefreshActiveEffectButton();
        }

        private Vector2 ResolveActiveEffectButtonSize(RectTransform targetParent)
        {
            var endTurnRect = _battleBootstrapper?.EndTurnButtonRect;
            if (endTurnRect == null)
            {
                return DefaultActiveEffectButtonSize;
            }

            var endTurnSize = endTurnRect.rect.size;
            if (endTurnSize.x <= 0f || endTurnSize.y <= 0f)
            {
                endTurnSize = endTurnRect.sizeDelta;
            }

            if (endTurnSize.x <= 0f || endTurnSize.y <= 0f)
            {
                return DefaultActiveEffectButtonSize;
            }

            if (targetParent != null)
            {
                var endTurnScale = endTurnRect.lossyScale;
                var parentScale = targetParent.lossyScale;
                if (Mathf.Abs(parentScale.x) > 0.0001f && Mathf.Abs(parentScale.y) > 0.0001f &&
                    Mathf.Abs(endTurnScale.x) > 0.0001f && Mathf.Abs(endTurnScale.y) > 0.0001f)
                {
                    return new Vector2(
                        endTurnSize.x * (Mathf.Abs(endTurnScale.x) / Mathf.Abs(parentScale.x)),
                        endTurnSize.y * (Mathf.Abs(endTurnScale.y) / Mathf.Abs(parentScale.y)));
                }
            }

            return endTurnSize;
        }

        private void RefreshActiveEffectButton()
        {
            if (_activeEffectTile == null) return;
            var state = _battleBootstrapper?.CurrentBattleState;
            var valid = isActiveAndEnabled && _battleBootstrapper != null && !_battleBootstrapper.IsBusy &&
                !_isDraggingCard && !_isRobotFusionSelectionMode && string.IsNullOrWhiteSpace(_selectedCardId) &&
                ActiveEffectService.CanOfferActivation(state, PlayerId.Player, _activeEffectTile.Coord) &&
                state.PlayerBoard.GetOccupant(_activeEffectTile.Coord)?.RuntimeId == _activeEffectRuntimeId;
            if (!valid) { HideActiveEffectButton(); return; }
            _activeEffectButton.interactable = true;
            _activeEffectButton.transform.SetAsLastSibling();
        }

        private void ClearActiveEffectTargetSelection()
        {
            _isActiveEffectTargetSelectionMode = false;
            _pendingActiveEffectSourceCoord = default;
            _pendingActiveEffectRuntimeId = string.Empty;
        }

        private void HighlightActiveEffectTargets(BattleState battleState)
        {
            if (_boardPresenter?.PlayerTileViews == null || battleState?.PlayerBoard == null)
            {
                return;
            }

            foreach (var tileView in _boardPresenter.PlayerTileViews)
            {
                if (tileView == null) continue;
                if (tileView.Coord == _pendingActiveEffectSourceCoord)
                {
                    tileView.SetHighlight(BattleHighlightState.Selected);
                    continue;
                }

                var occupant = battleState.PlayerBoard.GetOccupant(tileView.Coord);
                if (GigaFactoryRules.IsEligibleCopyTarget(occupant))
                {
                    tileView.SetHighlight(BattleHighlightState.SpellTarget);
                }
            }
        }

        private void ActivateSelectedEffect()
        {
            if (_activeEffectTile == null || _battleBootstrapper == null) return;
            var tile = _activeEffectTile;
            var runtimeId = _activeEffectRuntimeId;
            var state = _battleBootstrapper.CurrentBattleState;
            var occupant = state?.PlayerBoard?.GetOccupant(tile.Coord);
            if (ActiveEffectService.RequiresTargetSelection(occupant))
            {
                if (!ActiveEffectService.CanOfferActivation(state, PlayerId.Player, tile.Coord))
                {
                    HideActiveEffectButton();
                    return;
                }

                var costFailure = ActiveEffectService.GetCostFailureMessage(state, PlayerId.Player, tile.Coord);
                if (!string.IsNullOrEmpty(costFailure))
                {
                    _interactionStatus = costFailure;
                    _battleBootstrapper.ShowCommandErrorToast(costFailure);
                    RefreshActiveEffectButton();
                    return;
                }

                HideActiveEffectButton();
                ClearCardSelection();
                ClearUnitSelection();
                _isActiveEffectTargetSelectionMode = true;
                _pendingActiveEffectSourceCoord = tile.Coord;
                _pendingActiveEffectRuntimeId = runtimeId;
                _interactionStatus = "복사할 아군 기계 종족 유닛을 선택하세요.";
                RefreshHighlights();
                return;
            }

            if (_battleBootstrapper.TryActivatePlayerEffect(tile.Coord, runtimeId, out _interactionStatus))
            {
                HideActiveEffectButton(); // Hide after accepted/sent requests, but retain it after a cost failure.
                if (_hasSelectedUnit)
                {
                    ClearUnitSelection();
                }
            }
            else
                RefreshActiveEffectButton();
        }

        private void OnDisable()
        {
            HideActiveEffectButton();
            ClearActiveEffectTargetSelection();
            if (_isDraggingCard)
            {
                ClearCardSelection();
                ClearHandCardDragState();
            }

            if (_isDraggingUnitAttack)
            {
                ClearUnitSelection();
            }
        }

        private void HandleTileClicked(TileView tileView)
        {
            if (_isDraggingCard)
            {
                return;
            }

            if (tileView == null)
            {
                return;
            }

            if (_battleBootstrapper == null)
            {
                _interactionStatus = "Battle bootstrapper is not assigned.";
                return;
            }

            if (_battleBootstrapper.IsBusy)
            {
                _interactionStatus = "Animations are still resolving.";
                return;
            }

            if (_battleBootstrapper.CurrentBattleState?.Phase == PhaseType.Mulligan)
            {
                _interactionStatus = "멀리건을 확정한 뒤 전장을 조작할 수 있습니다.";
                return;
            }

            HideActiveEffectButton();
            if (_isActiveEffectTargetSelectionMode)
            {
                var activeBattleState = _battleBootstrapper.CurrentBattleState;
                var candidate = tileView.OwnerId == PlayerId.Player
                    ? activeBattleState?.PlayerBoard?.GetOccupant(tileView.Coord)
                    : null;
                if (GigaFactoryRules.IsEligibleCopyTarget(candidate))
                {
                    var sourceCoord = _pendingActiveEffectSourceCoord;
                    var sourceRuntimeId = _pendingActiveEffectRuntimeId;
                    ClearActiveEffectTargetSelection();
                    _battleBootstrapper.TryActivatePlayerEffect(sourceCoord, sourceRuntimeId, tileView.Coord, out _interactionStatus);
                    RefreshHighlights();
                    return;
                }

                ClearActiveEffectTargetSelection();
                _interactionStatus = "기가 팩토리 대상 선택을 취소했습니다.";
                RefreshHighlights();
                return;
            }

            if (!_isRobotFusionSelectionMode && !_hasSelectedUnit && string.IsNullOrWhiteSpace(_selectedCardId) &&
                tileView.OwnerId == PlayerId.Player &&
                ActiveEffectService.CanOfferActivation(_battleBootstrapper.CurrentBattleState, PlayerId.Player, tileView.Coord))
            {
                var activeOccupant = _battleBootstrapper.CurrentBattleState?.PlayerBoard?.GetOccupant(tileView.Coord);
                if (activeOccupant != null && CanOccupantAct(activeOccupant))
                {
                    SetUnitSelection(tileView.Coord);
                    _interactionStatus = BuildOccupantSelectionMessage(tileView.Coord, activeOccupant);
                }

                ShowActiveEffectButton(tileView);
                return;
            }

            if (_isRobotFusionSelectionMode)
            {
                HandleRobotFusionTileClicked(tileView);
                return;
            }

            if (!string.IsNullOrWhiteSpace(_selectedCardId))
            {
                if (tileView.OwnerId == PlayerId.Player)
                {
                    var playerBattleState = _battleBootstrapper.CurrentBattleState;
                    var playerOccupant = playerBattleState?.PlayerBoard?.GetOccupant(tileView.Coord);
                    if (playerOccupant != null && CanSelectedCardTargetOccupant(playerBattleState, playerOccupant))
                    {
                        var wasPlayedOnAlly = _battleBootstrapper.TryUsePlayerCardOnTile(
                            _selectedCardId,
                            _selectedHandCardRuntimeId,
                            tileView.OwnerId,
                            tileView.Coord,
                            out var alliedTargetMessage);
                        _interactionStatus = alliedTargetMessage;

                        if (wasPlayedOnAlly)
                        {
                            ClearCardSelection();
                        }

                        return;
                    }

                    if (playerOccupant != null)
                    {
                        ClearCardSelection();

                        if (!CanOccupantAct(playerOccupant))
                        {
                            _interactionStatus = "This occupant cannot currently move or attack.";
                            return;
                        }

                        SetUnitSelection(tileView.Coord);
                        _interactionStatus = BuildOccupantSelectionMessage(tileView.Coord, playerOccupant);
                        return;
                    }
                }

                var selectedCardId = _selectedCardId;
                var selectedBattleState = _battleBootstrapper.CurrentBattleState;
                if (!CanCardUseOnTile(selectedBattleState, selectedCardId, tileView))
                {
                    if (ShouldShowCardUseFailureToast(selectedBattleState, selectedCardId))
                    {
                        _interactionStatus = BuildCardDragFailureMessage(selectedBattleState, selectedCardId, dragReleasedUpwardEnough: false);
                        _battleBootstrapper.ShowCommandErrorToast(_interactionStatus);
                        return;
                    }

                    _interactionStatus = string.Empty;
                    return;
                }

                var wasPlayed = _battleBootstrapper.TryUsePlayerCardOnTile(
                    selectedCardId,
                    _selectedHandCardRuntimeId,
                    tileView.OwnerId,
                    ResolveCardTargetCoord(selectedCardId, tileView),
                    out var message);
                _interactionStatus = message;

                if (wasPlayed)
                {
                    ClearCardSelection();
                }

                return;
            }

            if (tileView.OwnerId != PlayerId.Player)
            {
                if (!_hasSelectedUnit)
                {
                    _interactionStatus = "Select a hand card first, or click your own occupant to prepare a move or attack.";
                    return;
                }

                var attackFromCoord = new TileCoord(_selectedUnitColumn, _selectedUnitRow);
                var wasAttacked = _battleBootstrapper.TryAttackWithPlayerOccupant(attackFromCoord, tileView.Coord, out var attackMessage);
                _interactionStatus = attackMessage;

                if (wasAttacked)
                {
                    ClearUnitSelection();
                }

                return;
            }

            var battleState = _battleBootstrapper.CurrentBattleState;
            var occupant = battleState?.PlayerBoard?.GetOccupant(tileView.Coord);

            if (!_hasSelectedUnit)
            {
                if (occupant == null)
                {
                    _interactionStatus = "Click one of your own occupants first, or select a hand card.";
                    return;
                }

                if (!CanOccupantAct(occupant))
                {
                    if (ActiveEffectService.CanOfferActivation(battleState, PlayerId.Player, tileView.Coord))
                    {
                        ClearUnitSelection();
                        ShowActiveEffectButton(tileView);
                        return;
                    }

                    _interactionStatus = "This occupant cannot currently move or attack.";
                    return;
                }

                SetUnitSelection(tileView.Coord);
                _interactionStatus = BuildOccupantSelectionMessage(tileView.Coord, occupant);
                return;
            }

            var fromCoord = new TileCoord(_selectedUnitColumn, _selectedUnitRow);
            if (fromCoord == tileView.Coord)
            {
                ClearUnitSelection();
                _interactionStatus = $"Cancelled unit selection at {fromCoord}.";
                return;
            }

            if (occupant != null)
            {
                var selectedOccupant = battleState?.PlayerBoard?.GetOccupant(fromCoord);
                if (CanOccupantMove(selectedOccupant) && CanOccupantMove(occupant))
                {
                    var wasSwapped = _battleBootstrapper.TryMovePlayerOccupant(fromCoord, tileView.Coord, out var swapMessage);
                    _interactionStatus = swapMessage;

                    if (wasSwapped)
                    {
                        ClearUnitSelection();
                    }

                    return;
                }

                if (!CanOccupantAct(occupant))
                {
                    if (ActiveEffectService.CanOfferActivation(battleState, PlayerId.Player, tileView.Coord))
                    {
                        ClearUnitSelection();
                        ShowActiveEffectButton(tileView);
                        return;
                    }

                    _interactionStatus = "This occupant cannot currently move or attack.";
                    return;
                }

                SetUnitSelection(tileView.Coord);
                _interactionStatus = BuildOccupantSelectionMessage(tileView.Coord, occupant);
                if (ActiveEffectService.CanOfferActivation(battleState, PlayerId.Player, tileView.Coord))
                {
                    ShowActiveEffectButton(tileView);
                }
                return;
            }

            var wasMoved = _battleBootstrapper.TryMovePlayerOccupant(fromCoord, tileView.Coord, out var moveMessage);
            _interactionStatus = moveMessage;

            if (wasMoved || !CanOccupantAct(battleState?.PlayerBoard?.GetOccupant(fromCoord)))
            {
                ClearUnitSelection();
            }
        }

        private void HighlightCardTargets(BattleState battleState)
        {
            if (_boardPresenter == null || _battleBootstrapper == null || _battleBootstrapper.IsBusy ||
                !TryGetPlayableCardDefinition(battleState, _selectedCardId, out var definition))
            {
                return;
            }

            var highlight = definition.CardType == CardType.Spell
                ? BattleHighlightState.SpellTarget
                : BattleHighlightState.Playable;
            HighlightCardTargetsOnTiles(battleState, _boardPresenter.PlayerTileViews, highlight);
            HighlightCardTargetsOnTiles(battleState, _boardPresenter.AITileViews, highlight);
        }

        private void HighlightCardTargetsOnTiles(BattleState battleState, TileView[] tiles, BattleHighlightState highlight)
        {
            foreach (var tileView in tiles)
            {
                // Selection hints and actual tile use share one legality check.
                if (CanCardUseOnTile(battleState, _selectedCardId, tileView))
                    tileView.SetHighlight(highlight);
            }
        }

        private bool CanSelectedCardTargetOccupant(BattleState battleState, OccupantState occupant)
        {
            if (battleState == null ||
                occupant == null ||
                !_battleBootstrapper.TryGetCardDefinition(_selectedCardId, out var definition) ||
                definition == null ||
                !battleState.Player.Hand.Contains(_selectedCardId) ||
                !battleState.Player.Resources.CanAfford(definition.Cost))
            {
                return false;
            }

            if (definition.HasTrap) return false;

            if (definition is DamageSpellCardDefinition)
            {
                return occupant.CanBeAffected;
            }

            if (definition is not ScriptedSpellCardDefinition scriptedSpellDefinition)
            {
                return false;
            }

            if (string.Equals(scriptedSpellDefinition.EffectId, "firewall", StringComparison.Ordinal))
            {
                return true;
            }

            if (TryEvaluateDirectTargetSpell(scriptedSpellDefinition, battleState, occupant.OwnerId, occupant.Position, out var directTargetLegal))
                return directTargetLegal;

            if (string.Equals(scriptedSpellDefinition.EffectId, GuRules.EffectId, StringComparison.Ordinal))
            {
                return occupant.OwnerId == PlayerId.AI &&
                       GuRules.TryFindDestination(battleState, PlayerId.Player, out _) &&
                       GuRules.IsLegalTarget(
                           battleState,
                           PlayerId.Player,
                           PlayerId.AI,
                           occupant.Position);
            }

            if (string.Equals(scriptedSpellDefinition.EffectId, HuanShuRules.EffectId, StringComparison.Ordinal))
            {
                return occupant.OwnerId == PlayerId.AI &&
                       HuanShuRules.IsLegalTarget(
                           battleState,
                           PlayerId.Player,
                           PlayerId.AI,
                           occupant.Position);
            }

            return string.Equals(scriptedSpellDefinition.EffectId, "cheonra_jimang", StringComparison.Ordinal) &&
                   occupant.Kind == OccupantKind.Unit &&
                   occupant.CanBeAffected;
        }

        private void HighlightSelectedUnit(BattleState battleState)
        {
            var selectedCoord = new TileCoord(_selectedUnitColumn, _selectedUnitRow);
            var selectedTileView = FindTileView(_boardPresenter.PlayerTileViews, selectedCoord);
            selectedTileView?.SetHighlight(BattleHighlightState.Selected);

            if (battleState.Phase != PhaseType.Main || battleState.ActivePlayerId != PlayerId.Player)
            {
                return;
            }

            var selectedOccupant = battleState.PlayerBoard.GetOccupant(selectedCoord);
            if (selectedOccupant == null)
            {
                return;
            }

            if (CanOccupantMove(selectedOccupant))
            {
                foreach (var tileView in _boardPresenter.PlayerTileViews)
                {
                    if (tileView == null || tileView.Coord == selectedCoord)
                    {
                        continue;
                    }

                    var occupant = battleState.PlayerBoard.GetOccupant(tileView.Coord);
                    if (occupant == null)
                    {
                        tileView.SetHighlight(BattleHighlightState.MoveTarget);
                        continue;
                    }

                    if (CanOccupantMove(occupant))
                    {
                        tileView.SetHighlight(BattleHighlightState.SwapTarget);
                    }
                }
            }

            if (!CanOccupantAttack(selectedOccupant))
            {
                return;
            }

            foreach (var targetCoord in _targetingService.GetLegalTargets(battleState, PlayerId.Player, selectedCoord))
            {
                var targetTileView = FindTileView(_boardPresenter.AITileViews, targetCoord);
                targetTileView?.SetHighlight(BattleHighlightState.AttackTarget);
            }
        }

        private void ClearAllHighlights()
        {
            if (_handPresenter != null)
            {
                foreach (var handCardView in _handPresenter.HandCardViews)
                {
                    handCardView?.SetHighlight(BattleHighlightState.None);
                }
            }

            if (_boardPresenter != null)
            {
                foreach (var tileView in _boardPresenter.PlayerTileViews)
                {
                    tileView?.SetHighlight(BattleHighlightState.None);
                }

                foreach (var tileView in _boardPresenter.AITileViews)
                {
                    tileView?.SetHighlight(BattleHighlightState.None);
                }
            }
        }

        private void HighlightSelectedHandCard()
        {
            if (_handPresenter == null || _selectedSlotIndex < 0)
            {
                return;
            }

            foreach (var handCardView in _handPresenter.HandCardViews)
            {
                if (handCardView == null)
                {
                    continue;
                }

                if (handCardView.SlotIndex == _selectedSlotIndex &&
                    handCardView.HasCard &&
                    handCardView.CardId == _selectedCardId &&
                    handCardView.RuntimeId == _selectedHandCardRuntimeId)
                {
                    handCardView.SetHighlight(BattleHighlightState.Selected);
                    return;
                }
            }
        }

        private void HighlightDragHoverTarget()
        {
            if (_dragHoveredTileView == null)
            {
                return;
            }

            if (_battleBootstrapper != null &&
                _battleBootstrapper.TryGetCardDefinition(_draggedCardId, out var definition) &&
                IsBiochemicalBombDefinition(definition))
            {
                var startColumn = BiochemicalBombRules.ResolveStartColumnFromHoveredColumn(
                    _dragHoveredTileView.Coord.Column);
                foreach (var tileView in _boardPresenter.AITileViews)
                {
                    if (tileView != null &&
                        BiochemicalBombRules.ContainsColumn(startColumn, tileView.Coord.Column))
                    {
                        tileView.SetHighlight(BattleHighlightState.DragHoverTarget);
                    }
                }

                return;
            }

            if (_battleBootstrapper != null &&
                _battleBootstrapper.TryGetCardDefinition(_draggedCardId, out var cryoDefinition) &&
                (IsCryoGrenadeDefinition(cryoDefinition) || IsWhitePhosphorusGrenadeDefinition(cryoDefinition)))
            {
                var startColumn = CryoGrenadeRules.ResolveStartColumnFromHoveredColumn(
                    _dragHoveredTileView.Coord.Column);
                var tiles = _dragHoveredTileView.OwnerId == PlayerId.Player
                    ? _boardPresenter.PlayerTileViews
                    : _boardPresenter.AITileViews;
                foreach (var tileView in tiles)
                {
                    if (tileView != null &&
                        CryoGrenadeRules.ContainsColumn(startColumn, tileView.Coord.Column))
                    {
                        tileView.SetHighlight(BattleHighlightState.DragHoverTarget);
                    }
                }

                return;
            }

            if (_battleBootstrapper != null &&
                _battleBootstrapper.TryGetCardDefinition(_draggedCardId, out var spearDefinition) &&
                IsFireSpearDefinition(spearDefinition))
            {
                var tiles = _dragHoveredTileView.OwnerId == PlayerId.Player
                    ? _boardPresenter.PlayerTileViews : _boardPresenter.AITileViews;
                foreach (var tile in tiles)
                    if (tile != null && tile.Coord.Column == _dragHoveredTileView.Coord.Column)
                        tile.SetHighlight(BattleHighlightState.DragHoverTarget);
                return;
            }

            if (_battleBootstrapper != null &&
                _battleBootstrapper.TryGetCardDefinition(_draggedCardId, out var firewallDefinition) &&
                firewallDefinition is ScriptedSpellCardDefinition firewall &&
                string.Equals(firewall.EffectId, "firewall", StringComparison.Ordinal))
            {
                var tiles = _dragHoveredTileView.OwnerId == PlayerId.Player
                    ? _boardPresenter.PlayerTileViews : _boardPresenter.AITileViews;
                foreach (var tile in tiles)
                    if (tile != null && tile.Coord.Row == _dragHoveredTileView.Coord.Row)
                        tile.SetHighlight(BattleHighlightState.DragHoverTarget);
                return;
            }

            _dragHoveredTileView.SetHighlight(BattleHighlightState.DragHoverTarget);
        }

        private static TileView FindTileView(TileView[] tileViews, TileCoord coord)
        {
            if (tileViews == null)
            {
                return null;
            }

            foreach (var tileView in tileViews)
            {
                if (tileView != null && tileView.Coord == coord)
                {
                    return tileView;
                }
            }

            return null;
        }

        private void SetCardSelection(string cardId, string handCardRuntimeId, int slotIndex)
        {
            HideActiveEffectButton();
            ClearUnitSelection();
            _selectedCardId = cardId ?? string.Empty;
            _selectedHandCardRuntimeId = handCardRuntimeId ?? string.Empty;
            _selectedSlotIndex = slotIndex;
        }

        private void ClearCardSelection()
        {
            _selectedCardId = string.Empty;
            _selectedHandCardRuntimeId = string.Empty;
            _selectedSlotIndex = -1;
        }

        private void ClearHandCardDragState()
        {
            if (_handWasExpandedBeforeDrag && !_isSubmittingHandCardDrop)
                _handPresenter?.SetExpanded(true);
            _handWasExpandedBeforeDrag = false;
            _dragHasLeftHand = false;
            _dragReturnedToHand = false;
            _hasDragReturnHorizontalBounds = false;
            _dragReturnHorizontalBounds = Vector2.zero;
            _isDraggingCard = false;
            _draggedCardId = string.Empty;
            _draggedHandCardRuntimeId = string.Empty;
            _draggedSlotIndex = -1;
            _dragStartScreenPosition = Vector2.zero;
            _dragCurrentScreenPosition = Vector2.zero;
            _dragHoveredTileView = null;
        }

        private void SetUnitSelection(TileCoord coord)
        {
            ClearCardSelection();
            _hasSelectedUnit = true;
            _selectedUnitColumn = coord.Column;
            _selectedUnitRow = coord.Row;
        }

        private bool _isDraggingUnitAttack;
        private TileCoord _dragAttackSourceCoord;
        private TileView _dragAttackSourceTileView;
        private Vector2 _dragAttackCurrentScreenPosition;
        private TileView _dragHoveredAttackTileView;
        private DragAttackArrowView _dragAttackArrowView;

        private void ClearUnitSelection()
        {
            _hasSelectedUnit = false;
            _selectedUnitColumn = 0;
            _selectedUnitRow = 0;
            ClearUnitAttackDragState();
        }

        private void ClearUnitAttackDragState()
        {
            _isDraggingUnitAttack = false;
            _dragAttackSourceCoord = default;
            _dragAttackSourceTileView = null;
            _dragAttackCurrentScreenPosition = Vector2.zero;
            _dragHoveredAttackTileView = null;
            _dragAttackArrowView?.Hide();
        }

        private void HandleTileDragStarted(TileView sourceTile, Vector2 screenPosition)
        {
            if (sourceTile == null ||
                sourceTile.OwnerId != PlayerId.Player ||
                _isDraggingCard ||
                _isRobotFusionSelectionMode ||
                _battleBootstrapper == null ||
                _battleBootstrapper.IsBusy)
            {
                return;
            }

            var battleState = _battleBootstrapper.CurrentBattleState;
            if (!TryGetUnitDragSource(battleState, sourceTile.Coord, out _))
            {
                return;
            }

            HideActiveEffectButton();
            SetUnitSelection(sourceTile.Coord);
            _isDraggingUnitAttack = true;
            _dragAttackSourceCoord = sourceTile.Coord;
            _dragAttackSourceTileView = sourceTile;
            _dragAttackCurrentScreenPosition = screenPosition;
            _dragHoveredAttackTileView = ResolveLegalAttackDragTarget(screenPosition);
            _interactionStatus = $"Dragging unit from {sourceTile.Coord}. Release over an enemy occupant to attack, or over your own tile to move/swap.";
            RefreshHighlights();
            UpdateDragAttackArrowVisual();
        }

        private void HandleTileDragged(TileView sourceTile, Vector2 screenPosition)
        {
            if (!_isDraggingUnitAttack || sourceTile == null || sourceTile.Coord != _dragAttackSourceCoord)
            {
                return;
            }

            var battleState = _battleBootstrapper?.CurrentBattleState;
            if (_isDraggingCard ||
                _isRobotFusionSelectionMode ||
                _battleBootstrapper == null ||
                _battleBootstrapper.IsBusy ||
                !TryGetUnitDragSource(battleState, _dragAttackSourceCoord, out _))
            {
                ClearUnitSelection();
                RefreshHighlights();
                return;
            }

            _dragAttackSourceTileView = sourceTile;
            _dragAttackCurrentScreenPosition = screenPosition;
            _dragHoveredAttackTileView = ResolveLegalAttackDragTarget(screenPosition);
            RefreshHighlights();
            UpdateDragAttackArrowVisual();
        }

        private void RefreshActiveDragAttackArrow()
        {
            if (!_isDraggingUnitAttack)
            {
                return;
            }

            var battleState = _battleBootstrapper?.CurrentBattleState;
            if (_isDraggingCard ||
                _isRobotFusionSelectionMode ||
                _battleBootstrapper == null ||
                _battleBootstrapper.IsBusy ||
                _dragAttackSourceTileView == null ||
                !TryGetUnitDragSource(battleState, _dragAttackSourceCoord, out _))
            {
                ClearUnitSelection();
                return;
            }

            _dragAttackArrowView?.ShowOrUpdate(
                _dragAttackSourceTileView,
                _dragAttackCurrentScreenPosition,
                _dragHoveredAttackTileView != null);
        }

        private void UpdateDragAttackArrowVisual()
        {
            if (!_isDraggingUnitAttack || _dragAttackSourceTileView == null)
            {
                _dragAttackArrowView?.Hide();
                return;
            }

            EnsureDragAttackArrowView()?.ShowOrUpdate(
                _dragAttackSourceTileView,
                _dragAttackCurrentScreenPosition,
                _dragHoveredAttackTileView != null);
        }

        private DragAttackArrowView EnsureDragAttackArrowView()
        {
            if (_dragAttackArrowView != null)
            {
                return _dragAttackArrowView;
            }

            _dragAttackArrowView = GetComponentInChildren<DragAttackArrowView>(true);
            if (_dragAttackArrowView != null)
            {
                return _dragAttackArrowView;
            }

            var go = new GameObject("DragAttackArrowView", typeof(DragAttackArrowView));
            go.transform.SetParent(transform, false);
            _dragAttackArrowView = go.GetComponent<DragAttackArrowView>();
            return _dragAttackArrowView;
        }

        private void HandleTileDragEnded(TileView sourceTile, Vector2 screenPosition)
        {
            if (!_isDraggingUnitAttack || sourceTile == null || sourceTile.Coord != _dragAttackSourceCoord)
            {
                return;
            }

            var sourceCoord = _dragAttackSourceCoord;
            var battleState = _battleBootstrapper?.CurrentBattleState;
            var canSubmitAttack = !_isDraggingCard &&
                !_isRobotFusionSelectionMode &&
                _battleBootstrapper != null &&
                !_battleBootstrapper.IsBusy &&
                TryGetUnitAttackAttacker(battleState, sourceCoord, out _);

            var attackSubmitted = false;
            if (canSubmitAttack)
            {
                var targetTileView = ResolveHoveredTileView(
                    screenPosition,
                    tile => tile.OwnerId == PlayerId.AI &&
                            battleState.AIBoard?.GetOccupant(tile.Coord) != null);
                if (targetTileView != null)
                {
                    _battleBootstrapper.TryAttackWithPlayerOccupant(sourceCoord, targetTileView.Coord, out var attackMessage);
                    _interactionStatus = attackMessage;
                    attackSubmitted = true;
                }
            }

            // Dropping on one of your own tiles moves there (empty) or swaps with a movable occupant,
            // through the same MoveOccupantCommand path as click-to-move.
            if (!attackSubmitted &&
                !_isDraggingCard &&
                !_isRobotFusionSelectionMode &&
                _battleBootstrapper != null &&
                !_battleBootstrapper.IsBusy &&
                TryGetUnitDragSource(battleState, sourceCoord, out var mover) &&
                CanOccupantMove(mover))
            {
                var moveTileView = ResolveHoveredTileView(
                    screenPosition,
                    tile => IsLegalDragMoveTarget(battleState, sourceCoord, tile));
                if (moveTileView != null)
                {
                    _battleBootstrapper.TryMovePlayerOccupant(sourceCoord, moveTileView.Coord, out var moveMessage);
                    _interactionStatus = moveMessage;
                }
            }

            ClearUnitSelection();
            RefreshHighlights();
        }

        private void HandleTileDragCancelled(TileView sourceTile)
        {
            if (!_isDraggingUnitAttack)
            {
                return;
            }

            if (sourceTile != null && sourceTile.Coord != _dragAttackSourceCoord)
            {
                return;
            }

            ClearUnitSelection();
            RefreshHighlights();
        }

        private bool TryGetUnitDragSource(BattleState battleState, TileCoord sourceCoord, out OccupantState source)
        {
            source = null;
            if (battleState == null ||
                battleState.Phase != PhaseType.Main ||
                battleState.ActivePlayerId != PlayerId.Player)
            {
                return false;
            }

            source = battleState.PlayerBoard?.GetOccupant(sourceCoord);
            return CanOccupantAttack(source) || CanOccupantMove(source);
        }

        private static bool IsLegalDragMoveTarget(BattleState battleState, TileCoord sourceCoord, TileView tile)
        {
            if (battleState == null || tile == null || tile.OwnerId != PlayerId.Player || tile.Coord == sourceCoord)
            {
                return false;
            }

            var occupant = battleState.PlayerBoard?.GetOccupant(tile.Coord);
            return occupant == null || CanOccupantMove(occupant);
        }

        private bool TryGetUnitAttackAttacker(BattleState battleState, TileCoord attackerCoord, out OccupantState attacker)
        {
            attacker = null;
            if (battleState == null ||
                battleState.Phase != PhaseType.Main ||
                battleState.ActivePlayerId != PlayerId.Player)
            {
                return false;
            }

            attacker = battleState.PlayerBoard?.GetOccupant(attackerCoord);
            return CanOccupantAttack(attacker);
        }

        private TileView ResolveLegalAttackDragTarget(Vector2 screenPosition)
        {
            var battleState = _battleBootstrapper?.CurrentBattleState;
            if (!TryGetUnitDragSource(battleState, _dragAttackSourceCoord, out var source))
            {
                return null;
            }

            var canAttack = CanOccupantAttack(source);
            var canMove = CanOccupantMove(source);
            return ResolveHoveredTileView(
                screenPosition,
                tile => (canAttack && tile.OwnerId == PlayerId.AI &&
                         _targetingService.CanTarget(battleState, PlayerId.Player, _dragAttackSourceCoord, tile.Coord)) ||
                        (canMove && IsLegalDragMoveTarget(battleState, _dragAttackSourceCoord, tile)));
        }

        private void HighlightDragAttackTargets(BattleState battleState)
        {
            if (_boardPresenter == null ||
                _battleBootstrapper == null ||
                _battleBootstrapper.IsBusy ||
                !TryGetUnitDragSource(battleState, _dragAttackSourceCoord, out var source))
            {
                return;
            }

            var sourceTileView = FindTileView(_boardPresenter.PlayerTileViews, _dragAttackSourceCoord);
            sourceTileView?.SetHighlight(BattleHighlightState.Selected);

            if (CanOccupantMove(source))
            {
                foreach (var tileView in _boardPresenter.PlayerTileViews)
                {
                    if (!IsLegalDragMoveTarget(battleState, _dragAttackSourceCoord, tileView)) continue;
                    tileView.SetHighlight(battleState.PlayerBoard.GetOccupant(tileView.Coord) == null
                        ? BattleHighlightState.MoveTarget
                        : BattleHighlightState.SwapTarget);
                }
            }

            if (CanOccupantAttack(source))
            {
                foreach (var targetCoord in _targetingService.GetLegalTargets(battleState, PlayerId.Player, _dragAttackSourceCoord))
                {
                    var targetTileView = FindTileView(_boardPresenter.AITileViews, targetCoord);
                    targetTileView?.SetHighlight(BattleHighlightState.AttackTarget);
                }
            }

            _dragHoveredAttackTileView?.SetHighlight(BattleHighlightState.DragHoverTarget);
        }

        private void SyncRobotFusionSelectionState()
        {
            var battleState = _battleBootstrapper?.CurrentBattleState;
            var pending = battleState?.PendingRobotFusion;
            var hasLocalPendingFusion = pending != null && pending.OwnerId == PlayerId.Player;
            if (!hasLocalPendingFusion)
            {
                if (_isRobotFusionSelectionMode)
                {
                    ExitRobotFusionSelectionMode();
                }

                return;
            }

            if (!_isRobotFusionSelectionMode ||
                !string.Equals(_pendingRobotFusionCardId, pending.CardId, StringComparison.Ordinal))
            {
                EnterRobotFusionSelectionMode(pending.CardId);
            }

            for (var index = _selectedRobotFusionCoords.Count - 1; index >= 0; index -= 1)
            {
                if (!IsLivingFriendlyRobot(battleState, _selectedRobotFusionCoords[index]))
                {
                    _selectedRobotFusionCoords.RemoveAt(index);
                }
            }

            UpdateRobotFusionSelectionUi();
        }

        private void EnterRobotFusionSelectionMode(string cardId)
        {
            ClearCardSelection();
            ClearUnitSelection();
            ClearHandCardDragState();
            _selectedRobotFusionCoords.Clear();
            _pendingRobotFusionCardId = cardId ?? RobotFusionRules.CardId;
            _isRobotFusionSelectionMode = true;
            _interactionStatus = "합체할 살아 있는 아군 기계 유닛을 순서대로 선택하세요.";
            UpdateRobotFusionSelectionUi();
        }

        private void ExitRobotFusionSelectionMode()
        {
            _isRobotFusionSelectionMode = false;
            _pendingRobotFusionCardId = string.Empty;
            _selectedRobotFusionCoords.Clear();
            SetRobotFusionSelectionUiVisible(false);
        }

        private void HandleRobotFusionTileClicked(TileView tileView)
        {
            var battleState = _battleBootstrapper?.CurrentBattleState;
            if (tileView == null || tileView.OwnerId != PlayerId.Player ||
                !IsLivingFriendlyRobot(battleState, tileView.Coord))
            {
                _interactionStatus = "내 필드의 살아 있는 기계 유닛만 선택할 수 있습니다.";
                return;
            }

            var selectedIndex = _selectedRobotFusionCoords.IndexOf(tileView.Coord);
            if (selectedIndex >= 0)
            {
                _selectedRobotFusionCoords.RemoveAt(selectedIndex);
            }
            else
            {
                _selectedRobotFusionCoords.Add(tileView.Coord);
            }

            _interactionStatus = $"기계 {_selectedRobotFusionCoords.Count}기 선택됨.";
            UpdateRobotFusionSelectionUi();
        }

        private void ConfirmRobotFusionSelection()
        {
            if (!_isRobotFusionSelectionMode ||
                _selectedRobotFusionCoords.Count < RobotFusionRules.MinimumRobotCount ||
                _battleBootstrapper == null)
            {
                return;
            }

            var orderedTargets = new List<TileCoord>(_selectedRobotFusionCoords);
            _battleBootstrapper.TryResolvePlayerRobotFusion(
                _pendingRobotFusionCardId,
                orderedTargets,
                out var message);
            _interactionStatus = message;
        }

        private void HighlightRobotFusionTargets(BattleState battleState)
        {
            if (_boardPresenter == null || battleState == null)
            {
                return;
            }

            foreach (var tileView in _boardPresenter.PlayerTileViews)
            {
                if (tileView == null || !IsLivingFriendlyRobot(battleState, tileView.Coord))
                {
                    continue;
                }

                tileView.SetHighlight(_selectedRobotFusionCoords.Contains(tileView.Coord)
                    ? BattleHighlightState.Selected
                    : BattleHighlightState.SpellTarget);
            }
        }

        private static bool IsLivingFriendlyRobot(BattleState battleState, TileCoord coord)
        {
            return RobotFusionRules.IsEligibleRobot(battleState?.PlayerBoard?.GetOccupant(coord));
        }

        private bool CanOccupantAct(OccupantState occupant)
        {
            if (_battleBootstrapper?.TutorialAllowsImmobileSelection(occupant) == true) return true;
            return CanOccupantMove(occupant) || CanOccupantAttack(occupant);
        }

        private static bool CanOccupantMove(OccupantState occupant)
        {
            return occupant != null && !occupant.CannotMoveDueToState && occupant.CanMove;
        }

        private static bool CanOccupantAttack(OccupantState occupant)
        {
            if (occupant == null || occupant.CannotAttack || occupant.HasSummoningSickness || occupant.RemainingAttacksThisTurn <= 0 || occupant.Attack <= 0)
            {
                return false;
            }

            if (occupant is BuildingState buildingState && !buildingState.CanAttackAsBuilding)
            {
                return false;
            }

            return true;
        }

        private TileView ResolveLegalDragHoverTile(Vector2 screenPosition)
        {
            var battleState = _battleBootstrapper?.CurrentBattleState;
            if (!CanDragCardInCurrentState(battleState, _draggedCardId))
            {
                return null;
            }

            return ResolveHoveredTileView(
                screenPosition,
                tileView => CanCardUseOnTile(battleState, _draggedCardId, tileView));
        }

        private TileView ResolveHoveredTileView(Vector2 screenPosition, Func<TileView, bool> predicate)
        {
            foreach (var tileView in EnumerateAllTileViews())
            {
                if (tileView == null || !TileContainsScreenPoint(tileView, screenPosition))
                {
                    continue;
                }

                if (predicate == null || predicate(tileView))
                {
                    return tileView;
                }
            }

            return null;
        }

        private bool CanCardUseOnTile(BattleState battleState, string cardId, TileView tileView)
        {
            if (!TryGetPlayableCardDefinition(battleState, cardId, out var definition) || tileView == null)
            {
                return false;
            }

            switch (definition.CardType)
            {
                case CardType.Unit:
                case CardType.Building:
                    return tileView.OwnerId == PlayerId.Player &&
                           battleState.PlayerBoard.GetOccupant(tileView.Coord) == null;

                case CardType.Spell:
                    if (definition.HasTrap) return false;
                    if (definition is DamageSpellCardDefinition)
                    {
                        var board = tileView.OwnerId == PlayerId.Player
                            ? battleState.PlayerBoard
                            : battleState.AIBoard;
                        var target = board.GetOccupant(tileView.Coord);
                        return target?.CanBeAffected == true &&
                               (tileView.OwnerId == PlayerId.Player || !target.IsHiding);
                    }

                    if (definition is ScriptedSpellCardDefinition scriptedSpellDefinition &&
                        string.Equals(scriptedSpellDefinition.EffectId, "cheonra_jimang", StringComparison.Ordinal))
                    {
                        var board = tileView.OwnerId == PlayerId.Player ? battleState.PlayerBoard : battleState.AIBoard;
                        var target = board.GetOccupant(tileView.Coord);
                        return target?.Kind == OccupantKind.Unit &&
                               target.CanBeAffected &&
                               (tileView.OwnerId == PlayerId.Player || !target.IsHiding);
                    }

                    if (definition is ScriptedSpellCardDefinition firewallDefinition &&
                        string.Equals(firewallDefinition.EffectId, "firewall", StringComparison.Ordinal))
                    {
                        return tileView.OwnerId == PlayerId.Player || tileView.OwnerId == PlayerId.AI;
                    }

                    if (definition is ScriptedSpellCardDefinition earthquakeDefinition &&
                        (string.Equals(earthquakeDefinition.EffectId, EarthquakeRules.EffectId, StringComparison.Ordinal) ||
                         string.Equals(earthquakeDefinition.EffectId, MeteorRules.EffectId, StringComparison.Ordinal) ||
                         string.Equals(earthquakeDefinition.EffectId, FlashbangRules.EffectId, StringComparison.Ordinal) ||
                         string.Equals(earthquakeDefinition.EffectId, EmpRules.EffectId, StringComparison.Ordinal)))
                    {
                        // Whole enemy field includes empty tiles; the command itself is untargeted.
                        return tileView.OwnerId == PlayerId.AI;
                    }

                    if (definition is ScriptedSpellCardDefinition directSpell &&
                        TryEvaluateDirectTargetSpell(directSpell, battleState, tileView.OwnerId, tileView.Coord, out var directTargetLegal))
                    {
                        return directTargetLegal;
                    }

                    if (IsBiochemicalBombDefinition(definition))
                    {
                        return tileView.OwnerId == PlayerId.AI;
                    }

                    if (IsCryoGrenadeDefinition(definition) || IsWhitePhosphorusGrenadeDefinition(definition))
                    {
                        return tileView.OwnerId == PlayerId.Player || tileView.OwnerId == PlayerId.AI;
                    }

                    if (IsGuDefinition(definition))
                    {
                        return GuRules.IsLegalTarget(
                            battleState,
                            PlayerId.Player,
                            tileView.OwnerId,
                            tileView.Coord);
                    }

                    if (IsHuanShuDefinition(definition))
                    {
                        return HuanShuRules.IsLegalTarget(
                            battleState,
                            PlayerId.Player,
                            tileView.OwnerId,
                            tileView.Coord);
                    }

                    return false;

                default:
                    return false;
            }
        }

        private bool CanCardCastWithoutTarget(BattleState battleState, string cardId)
        {
            if (!TryGetPlayableCardDefinition(battleState, cardId, out var definition) || definition.CardType != CardType.Spell)
            {
                return false;
            }

            // Robot fusion starts a separate material-selection flow. Every other targetless
            // spell shares classification with the cast path and its automatic blue-shard VFX.
            return SpellCardUseRules.IsUntargeted(definition) || IsRobotFusionDefinition(definition);
        }

        private bool CanDragCardInCurrentState(BattleState battleState, string cardId)
        {
            return TryGetPlayableCardDefinition(battleState, cardId, out _);
        }

        private string BuildCardDragFailureMessage(BattleState battleState, string cardId, bool dragReleasedUpwardEnough)
        {
            if (_battleBootstrapper == null)
            {
                return "Battle bootstrapper is not assigned.";
            }

            if (battleState == null)
            {
                return "Battle is not ready.";
            }

            if (battleState.Phase != PhaseType.Main || battleState.ActivePlayerId != PlayerId.Player)
            {
                return "자신의 행동 턴에만 행동할 수 있습니다.";
            }

            if (string.IsNullOrWhiteSpace(cardId))
            {
                return "카드가 선택되지 않았습니다.";
            }

            if (!battleState.Player.Hand.Contains(cardId))
            {
                return "해당 카드가 핸드에 없습니다.";
            }

            if (!_battleBootstrapper.TryGetCardDefinition(cardId, out var definition) || definition == null)
            {
                return $"Card '{cardId}' definition was not found.";
            }

            if (!battleState.Player.Resources.CanAfford(definition.Cost))
            {
                return "자원이 부족합니다.";
            }

            if (!IsCardBoardConditionMet(battleState, definition))
            {
                if (IsRobotFusionDefinition(definition))
                {
                    return "살아 있는 아군 기계 유닛이 2기 이상 필요합니다.";
                }

                if (IsGuDefinition(definition))
                {
                    return GuRules.TryFindDestination(battleState, PlayerId.Player, out _)
                        ? "복종시킬 수 있는 상대방 유닛이 없습니다."
                        : "고독을 사용하려면 내 필드에 빈 타일이 필요합니다.";
                }

                if (IsHuanShuDefinition(definition))
                {
                    return "환술을 부여할 수 있는 상대방 유닛이 없습니다.";
                }

                if (definition.HasTrap) return HasDuplicateTrap(battleState, definition.CardId)
                    ? "이미 설치된 트랩입니다." : "마스터가 살아있지 않습니다.";

                return "해당 카드를 사용할 수 없는 상태입니다.";
            }

            if (definition.HasTrap) return "위로 드래그한 뒤 놓아 트랩을 설치하세요.";

            if (dragReleasedUpwardEnough && !CanCardCastWithoutTarget(battleState, cardId))
            {
                return $"Card '{cardId}' needs a valid target tile.";
            }

            return $"Release '{cardId}' over a valid target tile.";
        }

        private bool ShouldShowCardUseFailureToast(BattleState battleState, string cardId)
        {
            if (_battleBootstrapper == null ||
                battleState == null ||
                battleState.Phase != PhaseType.Main ||
                battleState.ActivePlayerId != PlayerId.Player ||
                string.IsNullOrWhiteSpace(cardId) ||
                !battleState.Player.Hand.Contains(cardId))
            {
                return true;
            }

            if (!_battleBootstrapper.TryGetCardDefinition(cardId, out var definition) || definition == null)
            {
                return true;
            }

            return !battleState.Player.Resources.CanAfford(definition.Cost) ||
                   !IsCardBoardConditionMet(battleState, definition);
        }

        private bool TryGetPlayableCardDefinition(BattleState battleState, string cardId, out CardDefinition definition)
        {
            definition = null;
            if (_battleBootstrapper == null ||
                battleState == null ||
                battleState.Phase != PhaseType.Main ||
                battleState.ActivePlayerId != PlayerId.Player ||
                string.IsNullOrWhiteSpace(cardId) ||
                !battleState.Player.Hand.Contains(cardId) ||
                !_battleBootstrapper.TryGetCardDefinition(cardId, out definition) ||
                definition == null)
            {
                return false;
            }

            return battleState.Player.Resources.CanAfford(definition.Cost) &&
                   IsCardBoardConditionMet(battleState, definition);
        }

        private static bool IsCardBoardConditionMet(BattleState battleState, CardDefinition definition)
        {
            if (definition.HasTrap)
                return battleState?.Player.Master?.IsAlive == true && !HasDuplicateTrap(battleState, definition.CardId);

            if (IsRobotFusionDefinition(definition))
            {
                return RobotFusionRules.CountLivingRobots(battleState?.PlayerBoard) >=
                       RobotFusionRules.MinimumRobotCount;
            }

            if (IsGuDefinition(definition))
            {
                return GuRules.CanCast(battleState, PlayerId.Player);
            }

            return !IsHuanShuDefinition(definition) ||
                   HuanShuRules.CanCast(battleState, PlayerId.Player);
        }

        private static bool HasDuplicateTrap(BattleState battle, string cardId)
        {
            if (battle == null) return false;
            foreach (var trap in battle.ArmedTraps)
                if (trap.OwnerId == PlayerId.Player && string.Equals(trap.CardId, cardId, StringComparison.Ordinal)) return true;
            return false;
        }

        private bool IsRobotFusionCard(BattleState battleState, string cardId)
        {
            return battleState != null &&
                   _battleBootstrapper != null &&
                   _battleBootstrapper.TryGetCardDefinition(cardId, out var definition) &&
                   IsRobotFusionDefinition(definition);
        }

        private static bool IsRobotFusionDefinition(CardDefinition definition)
        {
            return definition is ScriptedSpellCardDefinition scriptedSpell &&
                   string.Equals(scriptedSpell.EffectId, RobotFusionRules.EffectId, StringComparison.Ordinal);
        }

        private static bool IsGuDefinition(CardDefinition definition)
        {
            return definition is ScriptedSpellCardDefinition scriptedSpell &&
                   string.Equals(scriptedSpell.EffectId, GuRules.EffectId, StringComparison.Ordinal);
        }

        private static bool IsHuanShuDefinition(CardDefinition definition)
        {
            return definition is ScriptedSpellCardDefinition scriptedSpell &&
                   string.Equals(scriptedSpell.EffectId, HuanShuRules.EffectId, StringComparison.Ordinal);
        }

        private static bool TryEvaluateDirectTargetSpell(
            ScriptedSpellCardDefinition definition,
            BattleState battleState,
            PlayerId targetOwnerId,
            TileCoord targetCoord,
            out bool isLegal)
        {
            if (definition != null)
            {
                switch (definition.EffectId)
                {
                    case PlasmaShieldRules.EffectId:
                        isLegal = PlasmaShieldRules.IsLegalTarget(battleState, PlayerId.Player, targetOwnerId, targetCoord);
                        return true;
                    case ManaShieldRules.EffectId:
                        isLegal = ManaShieldRules.IsLegalTarget(battleState, PlayerId.Player, targetOwnerId, targetCoord);
                        return true;
                    case FireSpearRules.EffectId:
                        isLegal = FireSpearRules.IsLegalTarget(battleState, PlayerId.Player, targetOwnerId, targetCoord);
                        return true;
                    case AcupointSealRules.EffectId:
                        isLegal = AcupointSealRules.IsLegalTarget(battleState, PlayerId.Player, targetOwnerId, targetCoord);
                        return true;
                    case KillingStarRules.EffectId:
                        isLegal = KillingStarRules.IsLegalTarget(battleState, PlayerId.Player, targetOwnerId, targetCoord);
                        return true;
                    case StalactiteMilkRules.EffectId:
                        isLegal = StalactiteMilkRules.IsLegalTarget(battleState, PlayerId.Player, targetOwnerId, targetCoord);
                        return true;
                    case BioEnhancerRules.EffectId:
                        isLegal = BioEnhancerRules.IsLegalTarget(battleState, PlayerId.Player, targetOwnerId, targetCoord);
                        return true;
                    case LifeInjectorRules.EffectId:
                        isLegal = LifeInjectorRules.IsLegalTarget(battleState, PlayerId.Player, targetOwnerId, targetCoord);
                        return true;
                    case NanoMachineRules.EffectId:
                        isLegal = NanoMachineRules.IsLegalTarget(battleState, PlayerId.Player, targetOwnerId, targetCoord);
                        return true;
                    case HPPotionRules.EffectId:
                    case FastingPillRules.EffectId:
                        isLegal = HPPotionRules.IsLegalTarget(battleState, PlayerId.Player, targetOwnerId, targetCoord);
                        return true;
                    case JetpackRules.EffectId:
                        isLegal = JetpackRules.IsLegalTarget(battleState, PlayerId.Player, targetOwnerId, targetCoord);
                        return true;
                    case StarAbsorbingTomeRules.EffectId:
                        // Includes affordability: a Master target needs Qi 8 instead of the card's Qi 4.
                        isLegal = StarAbsorbingTomeRules.IsLegalTarget(battleState, PlayerId.Player, targetOwnerId, targetCoord);
                        return true;
                    case FormlessPoisionRules.EffectId:
                        isLegal = FormlessPoisionRules.IsLegalTarget(battleState, PlayerId.Player, targetOwnerId, targetCoord);
                        return true;
                }
            }

            isLegal = false;
            return false;
        }

        private static bool IsFireSpearDefinition(CardDefinition definition) =>
            definition is ScriptedSpellCardDefinition spell && spell.EffectId == FireSpearRules.EffectId;

        private static bool IsBiochemicalBombDefinition(CardDefinition definition)
        {
            return definition is ScriptedSpellCardDefinition scriptedSpell &&
                   string.Equals(
                       scriptedSpell.EffectId,
                       BiochemicalBombRules.EffectId,
                       StringComparison.Ordinal);
        }

        private static bool IsCryoGrenadeDefinition(CardDefinition definition)
        {
            return definition is ScriptedSpellCardDefinition scriptedSpell &&
                   string.Equals(
                       scriptedSpell.EffectId,
                       CryoGrenadeRules.EffectId,
                       StringComparison.Ordinal);
        }

        private static bool IsWhitePhosphorusGrenadeDefinition(CardDefinition definition)
        {
            return definition is ScriptedSpellCardDefinition scriptedSpell &&
                   string.Equals(
                       scriptedSpell.EffectId,
                       WhitePhosphorusGrenadeRules.EffectId,
                       StringComparison.Ordinal);
        }

        private TileCoord ResolveCardTargetCoord(string cardId, TileView tileView)
        {
            if (tileView == null ||
                _battleBootstrapper == null ||
                !_battleBootstrapper.TryGetCardDefinition(cardId, out var definition))
            {
                return tileView?.Coord ?? default;
            }

            if (IsBiochemicalBombDefinition(definition))
            {
                var startColumn = BiochemicalBombRules.ResolveStartColumnFromHoveredColumn(
                    tileView.Coord.Column);
                return new TileCoord(startColumn, 0);
            }

            if (IsCryoGrenadeDefinition(definition) || IsWhitePhosphorusGrenadeDefinition(definition))
            {
                var startColumn = CryoGrenadeRules.ResolveStartColumnFromHoveredColumn(
                    tileView.Coord.Column);
                return new TileCoord(startColumn, 0);
            }

            return tileView.Coord;
        }

        private void UpdateRobotFusionSelectionUi()
        {
            var shouldShow = _isRobotFusionSelectionMode &&
                             _selectedRobotFusionCoords.Count >= RobotFusionRules.MinimumRobotCount;
            SetRobotFusionSelectionUiVisible(shouldShow);
            if (_robotFusionConfirmButton != null)
            {
                _robotFusionConfirmButton.interactable = shouldShow &&
                                                         (_battleBootstrapper == null || !_battleBootstrapper.IsBusy);
            }
        }

        private void SetRobotFusionSelectionUiVisible(bool visible)
        {
            if (visible)
            {
                EnsureRobotFusionSelectionUi();
            }

            if (_robotFusionSelectionCanvasGroup == null)
            {
                return;
            }

            _robotFusionSelectionCanvasGroup.gameObject.SetActive(visible);
            _robotFusionSelectionCanvasGroup.alpha = visible ? 1f : 0f;
            _robotFusionSelectionCanvasGroup.interactable = visible;
            _robotFusionSelectionCanvasGroup.blocksRaycasts = visible;
        }

        private void EnsureRobotFusionSelectionUi(bool allowCreationInEditMode = false)
        {
            if (_robotFusionSelectionCanvasGroup == null)
            {
                foreach (var candidate in Resources.FindObjectsOfTypeAll<CanvasGroup>())
                {
                    if (candidate != null &&
                        candidate.gameObject.scene == gameObject.scene &&
                        string.Equals(candidate.gameObject.name, RobotFusionSelectionCanvasName, StringComparison.Ordinal))
                    {
                        _robotFusionSelectionCanvasGroup = candidate;
                        break;
                    }
                }
            }

            if (_robotFusionSelectionCanvasGroup != null)
            {
                _robotFusionConfirmButton ??=
                    _robotFusionSelectionCanvasGroup.GetComponentInChildren<Button>(includeInactive: true);
                _robotFusionConfirmButtonText ??=
                    _robotFusionConfirmButton?.GetComponentInChildren<Text>(includeInactive: true);
                BindRobotFusionConfirmButton();
                return;
            }

            if (!UnityEngine.Application.isPlaying && !allowCreationInEditMode)
            {
                return;
            }

            var canvasObject = new GameObject(
                RobotFusionSelectionCanvasName,
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(CanvasGroup));
            if (gameObject.scene.IsValid())
            {
                SceneManager.MoveGameObjectToScene(canvasObject, gameObject.scene);
            }

#if UNITY_EDITOR
            if (!UnityEngine.Application.isPlaying)
            {
                Undo.RegisterCreatedObjectUndo(canvasObject, "Create Robot Fusion Selection UI");
            }
#endif

            var canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.anchorMin = Vector2.zero;
            canvasRect.anchorMax = Vector2.one;
            canvasRect.offsetMin = Vector2.zero;
            canvasRect.offsetMax = Vector2.zero;

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 36000;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            _robotFusionSelectionCanvasGroup = canvasObject.GetComponent<CanvasGroup>();

            var buttonObject = new GameObject(
                "ConfirmFusionButton",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button));
            buttonObject.transform.SetParent(canvasObject.transform, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0.5f, 0f);
            buttonRect.anchorMax = new Vector2(0.5f, 0f);
            buttonRect.pivot = new Vector2(0.5f, 0.5f);
            buttonRect.anchoredPosition = new Vector2(0f, 260f);
            buttonRect.sizeDelta = new Vector2(280f, 96f);

            var buttonImage = buttonObject.GetComponent<Image>();
            buttonImage.color = new Color(0.58f, 0.10f, 0.08f, 0.96f);
            _robotFusionConfirmButton = buttonObject.GetComponent<Button>();
            var colors = _robotFusionConfirmButton.colors;
            colors.highlightedColor = new Color(0.78f, 0.18f, 0.12f, 1f);
            colors.pressedColor = new Color(0.38f, 0.05f, 0.04f, 1f);
            _robotFusionConfirmButton.colors = colors;

            var textObject = new GameObject(
                "Label",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Text));
            textObject.transform.SetParent(buttonObject.transform, false);
            var textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12f, 8f);
            textRect.offsetMax = new Vector2(-12f, -8f);
            _robotFusionConfirmButtonText = textObject.GetComponent<Text>();
            _robotFusionConfirmButtonText.text = "합체";
            _robotFusionConfirmButtonText.alignment = TextAnchor.MiddleCenter;
            _robotFusionConfirmButtonText.font = ResolveRobotFusionKoreanFont();
            _robotFusionConfirmButtonText.fontSize = 42;
            _robotFusionConfirmButtonText.fontStyle = FontStyle.Bold;
            _robotFusionConfirmButtonText.color = Color.white;
            _robotFusionConfirmButtonText.raycastTarget = false;

            BindRobotFusionConfirmButton();
            SetRobotFusionSelectionUiVisible(false);
        }

        private void BindRobotFusionConfirmButton()
        {
            if (_robotFusionConfirmButton == null)
            {
                return;
            }

            _robotFusionConfirmButton.onClick.RemoveListener(ConfirmRobotFusionSelection);
            _robotFusionConfirmButton.onClick.AddListener(ConfirmRobotFusionSelection);
            if (_robotFusionConfirmButtonText != null)
            {
                _robotFusionConfirmButtonText.text = "합체";
            }
        }

        private static Font ResolveRobotFusionKoreanFont()
        {
#if UNITY_EDITOR
            var editorFont = AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/TextMesh Pro/Fonts/Noto_Sans_KR/static/NotoSansKR-Bold.ttf");
            if (editorFont != null)
            {
                return editorFont;
            }
#endif
            if (s_robotFusionKoreanFont != null)
            {
                return s_robotFusionKoreanFont;
            }

            try
            {
                s_robotFusionKoreanFont = Font.CreateDynamicFontFromOSFont(KoreanFontCandidates, 42);
            }
            catch
            {
                s_robotFusionKoreanFont = null;
            }

            return s_robotFusionKoreanFont != null
                ? s_robotFusionKoreanFont
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

#if UNITY_EDITOR
        [ContextMenu("Materialize Robot Fusion Selection UI")]
        public void MaterializeRobotFusionSelectionUiForEditor()
        {
            if (this == null || UnityEngine.Application.isPlaying)
            {
                return;
            }

            EnsureRobotFusionSelectionUi(allowCreationInEditMode: true);
            EditorUtility.SetDirty(this);
            if (gameObject.scene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(gameObject.scene);
            }
        }
#endif

        private TileView[] EnumerateAllTileViews()
        {
            var playerTileViews = _boardPresenter == null ? Array.Empty<TileView>() : _boardPresenter.PlayerTileViews;
            var aiTileViews = _boardPresenter == null ? Array.Empty<TileView>() : _boardPresenter.AITileViews;
            var tileViews = new TileView[playerTileViews.Length + aiTileViews.Length];
            var index = 0;

            for (var i = 0; i < playerTileViews.Length; i++)
            {
                tileViews[index++] = playerTileViews[i];
            }

            for (var i = 0; i < aiTileViews.Length; i++)
            {
                tileViews[index++] = aiTileViews[i];
            }

            return tileViews;
        }

        private static bool TileContainsScreenPoint(TileView tileView, Vector2 screenPosition)
        {
            if (tileView == null)
            {
                return false;
            }

            var tileTextView = tileView.GetComponent<TileTextView>();
            return tileTextView != null && tileTextView.ContainsScreenPoint(screenPosition);
        }

        private static string BuildSelectionMessage(string cardId, int slotIndex)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                return "Select a hand card.";
            }

            return $"Selected '{cardId}' from slot {slotIndex}. Drag it onto a tile to use it, or drag upward to cast self-use spells.";
        }

        private string BuildDragMessage(string cardId)
        {
            if (_battleBootstrapper != null && _battleBootstrapper.TryGetCardDefinition(cardId, out var definition) && definition?.HasTrap == true)
                return "위로 드래그한 뒤 놓아 트랩을 설치하세요.";
            return $"Dragging '{cardId}'. Release over a valid tile to use it.";
        }

        private static string BuildOccupantSelectionMessage(TileCoord coord, OccupantState occupant)
        {
            var canMove = CanOccupantMove(occupant);
            var canAttack = CanOccupantAttack(occupant);

            if (canMove && canAttack)
            {
                return $"Selected occupant at {coord}. Click an empty player tile to move, another movable ally to swap, or an enemy tile to attack.";
            }

            if (canMove)
            {
                return $"Selected occupant at {coord}. Click an empty player tile to move it, or another movable ally to swap.";
            }

            return $"Selected occupant at {coord}. Click an enemy tile to attack.";
        }
    }
}
