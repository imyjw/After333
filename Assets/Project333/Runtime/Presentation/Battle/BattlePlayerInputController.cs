using System;
using System.Collections.Generic;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Hand;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Project333.Runtime.Presentation.Battle
{
    public sealed partial class BattlePlayerInputController : MonoBehaviour
    {
        private Button _activeEffectButton;
        private TileView _activeEffectTile;
        private string _activeEffectRuntimeId = string.Empty;
        private bool _isActiveEffectTargetSelectionMode;
        private TileCoord _pendingActiveEffectSourceCoord;
        private string _pendingActiveEffectRuntimeId = string.Empty;
        private string _pendingActiveEffectCardId = string.Empty;
        private bool _isDeployTargetSelectionMode;
        private string _pendingDeployCardId = string.Empty;
        private string _pendingDeployHandCardRuntimeId = string.Empty;
        private int _pendingDeploySlotIndex = -1;
        private TileCoord _pendingDeploySummonCoord;
        private BattleTargetSelectionBannerView _targetSelectionBanner;

        public bool IsActiveEffectTargetSelectionMode => _isActiveEffectTargetSelectionMode;
        public bool IsDeployTargetSelectionMode => _isDeployTargetSelectionMode;
        public BattleTargetSelectionBannerView TargetSelectionBanner => _targetSelectionBanner;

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
        private static Font s_koreanFont;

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
        // Drag return zone (2026-12-20): bottom 30% of screen within the center gap between both boards (+3% exit hysteresis).
        [SerializeField, Range(0.05f, 0.5f)] private float _dragReturnZoneHeightRatio = 0.30f;
        [SerializeField, Range(0f, 0.15f)] private float _dragReturnZoneExitMarginRatio = 0.03f;
        // 2026-11-30: the Active button looked small at the END button's size; scale it up (tunable in the Inspector).
        [SerializeField, Min(0.1f)] private float _activeEffectButtonSizeMultiplier = DefaultActiveEffectButtonSizeMultiplier;
        [SerializeField, Min(0f)] private float _backgroundDeselectMaxPointerTravel = 18f;
        [TextArea(2, 6)]
        [SerializeField] private string _interactionStatus = "Select a hand card.";
        private readonly TargetingService _targetingService = new TargetingService();
        private readonly List<RaycastResult> _backgroundDeselectRaycastResults = new List<RaycastResult>();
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

        public string SelectedCardId => _selectedCardId;

        public string SelectedHandCardRuntimeId => _selectedHandCardRuntimeId;

        public int SelectedSlotIndex => _selectedSlotIndex;

        public bool HasSelectedUnit => _hasSelectedUnit;

        public TileCoord SelectedUnitCoord => new TileCoord(_selectedUnitColumn, _selectedUnitRow);

        public string InteractionStatus => _interactionStatus;

        private void Start()
        {
            RebindViews();
        }

        private void Update()
        {
            RefreshActiveEffectButton();
            UpdateBackgroundDeselectInput();
        }

        private bool _hasHighlightSignature;
        private int _lastHighlightSignature;
        private Vector2Int _dragScreenSize;

        internal int HighlightRefreshCount { get; private set; }
        internal Vector2 DragReturnHorizontalBounds => _dragReturnHorizontalBounds;
        internal bool HasDragReturnHorizontalBounds => _hasDragReturnHorizontalBounds;

        private void LateUpdate()
        {
            ApplyQueuedHandCollapse();
            RefreshHighlightsIfDirty();
            RefreshActiveDragAttackArrow();
            PublishLiveIntent();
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
            if (_targetSelectionBanner != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(_targetSelectionBanner.gameObject);
                else DestroyImmediate(_targetSelectionBanner.gameObject);
                _targetSelectionBanner = null;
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
            ClearSelectionCore(restoreExpandedHand: true);
        }

        internal void ClearSelectionWithoutReexpandingHand()
        {
            ClearSelectionCore(restoreExpandedHand: false);
        }

        private void ClearSelectionCore(bool restoreExpandedHand)
        {
            HideActiveEffectButton();
            ClearActiveEffectTargetSelection();
            ClearDeployTargetSelection();
            ClearCardSelection();
            ClearUnitSelection();
            ForceCancelHandCardDrag(restoreExpanded: restoreExpandedHand);
            _hasHighlightSignature = false;
            _interactionStatus = "Selection cleared.";
        }

        private void ForceCancelHandCardDrag(bool restoreExpanded)
        {
            if (!_isDraggingCard)
            {
                return;
            }

            if (!restoreExpanded)
            {
                _handWasExpandedBeforeDrag = false;
            }

            ClearHandCardDragState();
            _handPresenter?.CancelActiveDrags();
            _hasHighlightSignature = false;
        }

        private bool CanPlayerInteractWithBoard(BattleState battleState)
        {
            return battleState != null &&
                   !battleState.IsEnded &&
                   battleState.Phase == PhaseType.Main &&
                   battleState.ActivePlayerId == PlayerId.Player &&
                   _battleBootstrapper != null &&
                   !_battleBootstrapper.IsBusy &&
                   !_battleBootstrapper.IsLocalConnectionRecovering;
        }

        private bool IsBlockedByBattleState(BattleState battleState)
        {
            return _battleBootstrapper != null && !CanPlayerInteractWithBoard(battleState);
        }

        internal void RefreshHighlightsIfDirty()
        {
            var battleState = _battleBootstrapper?.CurrentBattleState;
            EnforceNonInteractiveCleanup(battleState);

            var signature = ComputeHighlightSignature(battleState);
            if (_hasHighlightSignature && signature == _lastHighlightSignature)
            {
                return;
            }

            RefreshHighlights();
        }

        private void EnforceNonInteractiveCleanup(BattleState battleState)
        {
            if (_battleBootstrapper == null)
            {
                return;
            }

            if (battleState == null)
            {
                ForceCancelHandCardDrag(restoreExpanded: false);
                ClearUnitAttackDragState();
                return;
            }

            if (battleState.Phase == PhaseType.Mulligan ||
                battleState.IsEnded ||
                (_battleBootstrapper != null && _battleBootstrapper.IsLocalConnectionRecovering))
            {
                HideActiveEffectButton();
                ClearActiveEffectTargetSelection();
                ClearDeployTargetSelection();
                ClearCardSelection();
                ClearUnitSelection();
                ForceCancelHandCardDrag(restoreExpanded: false);
                return;
            }

            if (!CanPlayerInteractWithBoard(battleState))
            {
                HideActiveEffectButton();
                ClearActiveEffectTargetSelection();
                ClearDeployTargetSelection();
                if (_isDraggingCard)
                {
                    if (_selectedSlotIndex == _draggedSlotIndex &&
                        _selectedHandCardRuntimeId == _draggedHandCardRuntimeId)
                    {
                        ClearCardSelection();
                    }
                    ForceCancelHandCardDrag(restoreExpanded: false);
                }
                if (_isDraggingUnitAttack)
                {
                    ClearUnitAttackDragState();
                }
            }
        }

        [ContextMenu("Refresh Highlights")]
        public void RefreshHighlights()
        {
            var battleState = _battleBootstrapper?.CurrentBattleState;
            EnforceNonInteractiveCleanup(battleState);
            HighlightRefreshCount++;
            ClearAllHighlights();

            if (battleState == null)
            {
                HighlightSelectedHandCard();
                RecordHighlightSignature(null);
                return;
            }

            var isMulliganPhase = battleState.Phase == PhaseType.Mulligan;
            if (isMulliganPhase)
            {
                RecordHighlightSignature(battleState);
                return;
            }

            // Inspection stays available while commands are locked; destination hints do not.
            if (!CanPlayerInteractWithBoard(battleState))
            {
                HighlightSelectedHandCard();
                RecordHighlightSignature(battleState);
                return;
            }

            if (_isDeployTargetSelectionMode)
            {
                var pendingIsWeapon = _battleBootstrapper.TryGetCardDefinition(_pendingDeployCardId, out var pendingDef) &&
                                      pendingDef is WeaponSpellCardDefinition;
                var summonTileValid = pendingIsWeapon
                    ? WeaponRules.IsLegalTarget(battleState, PlayerId.Player, PlayerId.Player, _pendingDeploySummonCoord)
                    : battleState.PlayerBoard?.GetOccupant(_pendingDeploySummonCoord) == null;
                var handStillHasCard = !string.IsNullOrWhiteSpace(_pendingDeployCardId) &&
                                       battleState.Player?.Hand?.Contains(_pendingDeployCardId, _pendingDeployHandCardRuntimeId) == true;
                if (!summonTileValid || !handStillHasCard ||
                    !DeployRules.HasAnyLegalTarget(battleState, PlayerId.Player, _pendingDeployCardId))
                {
                    ClearDeployTargetSelection();
                }
                else
                {
                    HighlightDeployTargets(battleState);
                    RecordHighlightSignature(battleState);
                    return;
                }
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
                    RecordHighlightSignature(battleState);
                    return;
                }
            }

            HighlightPlayableHandCards(battleState);
            HighlightSelectedHandCard();

            if (_isDraggingCard)
            {
                HighlightDragHoverTarget();
                RecordHighlightSignature(battleState);
                return;
            }

            if (_isDraggingUnitAttack)
            {
                HighlightDragAttackTargets(battleState);
                RecordHighlightSignature(battleState);
                return;
            }

            if (_hasSelectedUnit)
            {
                HighlightSelectedUnit(battleState);
                RecordHighlightSignature(battleState);
                return;
            }

            if (!string.IsNullOrWhiteSpace(_selectedCardId))
            {
                HighlightCardTargets(battleState);
            }

            RecordHighlightSignature(battleState);
        }

        private void RecordHighlightSignature(BattleState battleState)
        {
            _lastHighlightSignature = ComputeHighlightSignature(battleState);
            _hasHighlightSignature = true;
        }

        private int ComputeHighlightSignature(BattleState battleState)
        {
            unchecked
            {
                var hash = 17;
                hash = hash * 31 + (_battleBootstrapper != null && _battleBootstrapper.IsBusy ? 1 : 0);
                hash = hash * 31 + (_battleBootstrapper != null && _battleBootstrapper.IsLocalConnectionRecovering ? 1 : 0);
                hash = hash * 31 + (_isDeployTargetSelectionMode ? 1 : 0);
                hash = hash * 31 + (_pendingDeployCardId != null ? StringComparer.Ordinal.GetHashCode(_pendingDeployCardId) : 0);
                hash = hash * 31 + (_pendingDeployHandCardRuntimeId != null ? StringComparer.Ordinal.GetHashCode(_pendingDeployHandCardRuntimeId) : 0);
                hash = hash * 31 + _pendingDeploySummonCoord.Column * 7 + _pendingDeploySummonCoord.Row;
                hash = hash * 31 + (_isActiveEffectTargetSelectionMode ? 1 : 0);
                hash = hash * 31 + (_pendingActiveEffectRuntimeId != null ? StringComparer.Ordinal.GetHashCode(_pendingActiveEffectRuntimeId) : 0);
                hash = hash * 31 + _pendingActiveEffectSourceCoord.Column * 7 + _pendingActiveEffectSourceCoord.Row;
                hash = hash * 31 + _selectedSlotIndex;
                hash = hash * 31 + (_selectedCardId != null ? StringComparer.Ordinal.GetHashCode(_selectedCardId) : 0);
                hash = hash * 31 + (_selectedHandCardRuntimeId != null ? StringComparer.Ordinal.GetHashCode(_selectedHandCardRuntimeId) : 0);
                hash = hash * 31 + (_hasSelectedUnit ? 1 : 0);
                hash = hash * 31 + _selectedUnitColumn * 7 + _selectedUnitRow;
                hash = hash * 31 + (_isDraggingCard ? 1 : 0);
                hash = hash * 31 + _draggedSlotIndex;
                hash = hash * 31 + (_draggedCardId != null ? StringComparer.Ordinal.GetHashCode(_draggedCardId) : 0);
                hash = hash * 31 + (_draggedHandCardRuntimeId != null ? StringComparer.Ordinal.GetHashCode(_draggedHandCardRuntimeId) : 0);
                hash = hash * 31 + (_dragHoveredTileView != null ? _dragHoveredTileView.GetInstanceID() : 0);
                hash = hash * 31 + (_isDraggingUnitAttack ? 1 : 0);
                hash = hash * 31 + _dragAttackSourceCoord.Column * 7 + _dragAttackSourceCoord.Row;
                hash = hash * 31 + (_dragHoveredAttackTileView != null ? _dragHoveredAttackTileView.GetInstanceID() : 0);

                if (_handPresenter != null && _handPresenter.HandCardViews != null)
                {
                    var views = _handPresenter.HandCardViews;
                    hash = hash * 31 + views.Length;
                    for (var i = 0; i < views.Length; i++)
                    {
                        var v = views[i];
                        if (v == null || !v.HasCard) { hash = hash * 31; continue; }
                        hash = hash * 31 + v.SlotIndex;
                        hash = hash * 31 + (v.CardId != null ? StringComparer.Ordinal.GetHashCode(v.CardId) : 0);
                        hash = hash * 31 + (v.RuntimeId != null ? StringComparer.Ordinal.GetHashCode(v.RuntimeId) : 0);
                    }
                }

                if (battleState == null)
                {
                    return hash;
                }

                hash = hash * 31 + (int)battleState.Phase;
                hash = hash * 31 + battleState.TurnNumber;
                hash = hash * 31 + (int)battleState.ActivePlayerId;
                hash = hash * 31 + (battleState.IsEnded ? 1 : 0);

                var res = battleState.Player?.Resources;
                if (res != null)
                {
                    hash = hash * 31 + res.Mana;
                    hash = hash * 31 + res.Qi;
                    hash = hash * 31 + res.Power;
                    hash = hash * 31 + res.Gold;
                }

                var handCards = battleState.Player?.Hand?.Cards;
                if (handCards != null)
                {
                    hash = hash * 31 + handCards.Count;
                    for (var i = 0; i < handCards.Count; i++)
                    {
                        var card = handCards[i];
                        if (card == null) continue;
                        hash = hash * 31 + (card.CardId != null ? StringComparer.Ordinal.GetHashCode(card.CardId) : 0);
                        hash = hash * 31 + (card.RuntimeId != null ? StringComparer.Ordinal.GetHashCode(card.RuntimeId) : 0);
                    }
                }

                hash = HashBoardForHighlights(hash, battleState.PlayerBoard);
                hash = HashBoardForHighlights(hash, battleState.AIBoard);
                return hash;
            }
        }

        private static int HashBoardForHighlights(int hash, BoardState board)
        {
            if (board == null) return hash;
            unchecked
            {
                for (var col = 0; col < BoardState.ColumnCount; col++)
                {
                    for (var row = 0; row < BoardState.RowCount; row++)
                    {
                        var occ = board.GetOccupant(new TileCoord(col, row));
                        if (occ == null)
                        {
                            hash = hash * 31;
                            continue;
                        }

                        hash = hash * 31 + (occ.RuntimeId != null ? StringComparer.Ordinal.GetHashCode(occ.RuntimeId) : 0);
                        hash = hash * 31 + occ.CurrentHp;
                        hash = hash * 31 + occ.Attack;
                        hash = hash * 31 + occ.RemainingAttacksThisTurn;
                        hash = hash * 31 + occ.LastActiveEffectTurnNumber;
                        var flags =
                            (occ.IsAlive ? 1 : 0) |
                            (occ.HasSummoningSickness ? 2 : 0) |
                            (occ.IsHiding ? 4 : 0) |
                            (occ.IsDrained ? 8 : 0) |
                            (occ.IsErasure ? 16 : 0) |
                            (occ.IsSealbound ? 32 : 0) |
                            (occ.IsStunned ? 64 : 0) |
                            (occ.IsFrozen ? 128 : 0) |
                            (occ.IsUnderHuanShu ? 256 : 0) |
                            (occ.IsInClosedDoorTraining ? 512 : 0) |
                            (occ.HasRevive ? 2048 : 0) |
                            (occ.ReviveUsed ? 4096 : 0) |
                            (occ.HasGrantedRevive ? 8192 : 0) |
                            (occ.HasPiercing ? 16384 : 0);
                        hash = hash * 31 + flags;
                        var weapon = occ.EquippedWeapon;
                        if (weapon != null)
                        {
                            hash = hash * 31 + weapon.Durability;
                            hash = hash * 31 + (weapon.CardId != null ? StringComparer.Ordinal.GetHashCode(weapon.CardId) : 0);
                        }
                    }
                }
                return hash;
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
        private bool _pointerBeganInTargetSelectionMode;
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
            if (_isDeployTargetSelectionMode)
            {
                ClearDeployTargetSelection();
                ClearCardSelection();
                _interactionStatus = After333Localization.T("battle.deploy_cancelled");
                RefreshHighlights();
                return;
            }

            if (_isActiveEffectTargetSelectionMode)
            {
                ClearActiveEffectTargetSelection();
                _interactionStatus = After333Localization.T("battle.giga_cancelled");
                RefreshHighlights();
                return;
            }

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
                _interactionStatus = After333Localization.T("battle.input_mulligan_center");
                return;
            }

            if (_handPresenter != null && !_handPresenter.IsExpanded)
            {
                if (_battleBootstrapper != null && !_battleBootstrapper.TutorialAllowsHandToggle()) return;
                _handPresenter.SetExpanded(true);
                ClearCardSelection();
                _battleBootstrapper?.TutorialHandInputCompleted(_handPresenter.IsExpanded, null);
                return;
            }

            if (_battleBootstrapper != null && !_battleBootstrapper.TutorialHandInputAllowed(handCardView?.CardId, handCardView?.RuntimeId)) return;

            if (_selectedSlotIndex == handCardView.SlotIndex &&
                _selectedCardId == handCardView.CardId &&
                _selectedHandCardRuntimeId == handCardView.RuntimeId)
            {
                ClearCardSelection();
                _battleBootstrapper?.NotifyIntroSelectionCancelled();
                _interactionStatus = $"Cancelled hand card selection from slot {handCardView.SlotIndex}.";
                return;
            }

            SetCardSelection(handCardView.CardId, handCardView.RuntimeId, handCardView.SlotIndex);
            _battleBootstrapper?.TutorialHandInputCompleted(true, _selectedCardId, _selectedHandCardRuntimeId);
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
            _pointerBeganInTargetSelectionMode = _isDeployTargetSelectionMode || _isActiveEffectTargetSelectionMode;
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
            var endTarget = ResolveTopScreenTarget(screenPosition);
            var beganInTargetSelection = _pointerBeganInTargetSelectionMode;
            var movedTooFar = _backgroundDeselectPointerMovedTooFar;
            var shouldTryDeselect = !movedTooFar &&
                                    !_backgroundDeselectPointerStartedOverPreservingTarget &&
                                    !_isDraggingCard;
            if (!movedTooFar && !_backgroundPointerStartedOverHandPreservingTarget &&
                !_isDraggingCard && !IsHandExpansionPreservingTarget(endTarget))
                _collapseHandAfterClick = true;
            ResetBackgroundDeselectPointer();

            if (beganInTargetSelection && !movedTooFar && !_isDraggingCard && !IsTileOrHandPointerTarget(endTarget))
            {
                CancelActiveTargetSelection();
                return;
            }

            if (shouldTryDeselect)
            {
                TryClearCardSelectionFromPointerTarget(endTarget);
            }
        }

        private void CancelActiveTargetSelection()
        {
            if (_isDeployTargetSelectionMode)
            {
                ClearDeployTargetSelection();
                ClearCardSelection();
                _interactionStatus = After333Localization.T("battle.deploy_cancelled");
                RefreshHighlights();
                return;
            }

            if (_isActiveEffectTargetSelectionMode)
            {
                ClearActiveEffectTargetSelection();
                _interactionStatus = After333Localization.T("battle.giga_cancelled");
                RefreshHighlights();
            }
        }

        private static bool IsTileOrHandPointerTarget(GameObject pointerTarget)
        {
            return pointerTarget != null &&
                   (pointerTarget.GetComponentInParent<HandCardView>() != null ||
                    pointerTarget.GetComponentInParent<TileView>() != null ||
                    pointerTarget.GetComponentInParent<TileTextView>() != null ||
                    pointerTarget.GetComponentInParent<TileLongPressRelay>() != null);
        }

        private void ResetBackgroundDeselectPointer()
        {
            _isTrackingBackgroundDeselectPointer = false;
            _backgroundDeselectPointerId = 0;
            _backgroundDeselectPointerStartPosition = Vector2.zero;
            _backgroundDeselectPointerMovedTooFar = false;
            _backgroundDeselectPointerStartedOverPreservingTarget = false;
            _backgroundPointerStartedOverHandPreservingTarget = false;
            _pointerBeganInTargetSelectionMode = false;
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
            if (IsSelectionPreservingPointerTarget(pointerTarget))
            {
                return;
            }

            if (_isDeployTargetSelectionMode)
            {
                ClearDeployTargetSelection();
                ClearCardSelection();
                _interactionStatus = After333Localization.T("battle.deploy_cancelled");
                RefreshHighlights();
                return;
            }

            if (_isActiveEffectTargetSelectionMode)
            {
                ClearActiveEffectTargetSelection();
                _interactionStatus = After333Localization.T("battle.giga_cancelled");
                RefreshHighlights();
                return;
            }

            if (string.IsNullOrWhiteSpace(_selectedCardId))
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
            if (_isDeployTargetSelectionMode)
            {
                ClearDeployTargetSelection();
                ClearCardSelection();
                _interactionStatus = After333Localization.T("battle.deploy_cancelled");
                RefreshHighlights();
                return;
            }

            if (_isActiveEffectTargetSelectionMode)
            {
                ClearActiveEffectTargetSelection();
                _interactionStatus = After333Localization.T("battle.giga_cancelled");
                RefreshHighlights();
                return;
            }

            if (handCardView == null || !handCardView.HasCard || string.IsNullOrWhiteSpace(handCardView.CardId))
            {
                return;
            }

            if (_battleBootstrapper?.CurrentBattleState?.Phase == PhaseType.Mulligan)
            {
                _interactionStatus = After333Localization.T("battle.input_mulligan_click");
                return;
            }

            if (_battleBootstrapper != null && (_battleBootstrapper.IsBusy || _battleBootstrapper.IsLocalConnectionRecovering))
            {
                _interactionStatus = "Animations are still resolving.";
                ShowActionBlockedReason(_battleBootstrapper.DescribeBlockedInput());
                return;
            }

            var currentState = _battleBootstrapper?.CurrentBattleState;
            if (currentState != null &&
                (currentState.IsEnded || currentState.Phase != PhaseType.Main || currentState.ActivePlayerId != PlayerId.Player))
            {
                return;
            }

            if (_handPresenter != null && !_handPresenter.IsExpanded)
            {
                if (_battleBootstrapper != null && !_battleBootstrapper.TutorialAllowsHandToggle()) return;
                _handPresenter.SetExpanded(true);
                _battleBootstrapper?.TutorialHandInputCompleted(_handPresenter.IsExpanded, null);
                return;
            }
            if (_battleBootstrapper != null && !_battleBootstrapper.TutorialHandInputAllowed(handCardView?.CardId, handCardView?.RuntimeId)) return;
            SetCardSelection(handCardView.CardId, handCardView.RuntimeId, handCardView.SlotIndex);
            _battleBootstrapper?.TutorialHandInputCompleted(true, _selectedCardId, _selectedHandCardRuntimeId);
            _isDraggingCard = true;
            _draggedCardId = handCardView.CardId;
            _draggedHandCardRuntimeId = handCardView.RuntimeId;
            _draggedSlotIndex = handCardView.SlotIndex;
            _dragStartScreenPosition = screenPosition;
            _dragCurrentScreenPosition = screenPosition;
            _dragScreenSize = new Vector2Int(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            _dragHoveredTileView = null;
            _handWasExpandedBeforeDrag = _handPresenter != null && _handPresenter.IsExpanded;
            _dragHasLeftHand = false;
            _dragReturnedToHand = false;
            RefreshDragReturnHorizontalBounds();
            _handPresenter?.SetExpanded(false);
            _interactionStatus = BuildDragMessage(handCardView.CardId);
        }

        private void RefreshDragReturnHorizontalBounds()
        {
            _hasDragReturnHorizontalBounds =
                (_boardPresenter != null && _boardPresenter.TryGetCenterGapHorizontalScreenBounds(out _dragReturnHorizontalBounds)) ||
                (_handPresenter != null && _handPresenter.TryGetDragReturnHorizontalBounds(out _dragReturnHorizontalBounds));
        }

        internal void HandleScreenSizeChangedDuringDrag(int newWidth, int newHeight)
        {
            if (!_isDraggingCard) return;
            var safeW = Mathf.Max(1, newWidth);
            var safeH = Mathf.Max(1, newHeight);
            if (_dragScreenSize.x == safeW && _dragScreenSize.y == safeH) return;
            if (_dragScreenSize.x > 0 && _dragScreenSize.y > 0)
            {
                _dragStartScreenPosition = new Vector2(
                    _dragStartScreenPosition.x * safeW / _dragScreenSize.x,
                    _dragStartScreenPosition.y * safeH / _dragScreenSize.y);
            }
            _dragScreenSize = new Vector2Int(safeW, safeH);
            RefreshDragReturnHorizontalBounds();
            _hasHighlightSignature = false;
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

            var battleState = _battleBootstrapper?.CurrentBattleState;
            if (IsBlockedByBattleState(battleState))
            {
                if (_selectedSlotIndex == _draggedSlotIndex &&
                    _selectedHandCardRuntimeId == _draggedHandCardRuntimeId)
                {
                    ClearCardSelection();
                }
                ForceCancelHandCardDrag(restoreExpanded: false);
                RefreshHighlights();
                return;
            }

            HandleScreenSizeChangedDuringDrag(Screen.width, Screen.height);
            _dragCurrentScreenPosition = screenPosition;
            _dragHoveredTileView = ResolveLegalDragHoverTile(screenPosition);
            UpdateDraggedHandExpansion(screenPosition);
        }

        private void UpdateDraggedHandExpansion(Vector2 screenPosition)
        {
            if (!_handWasExpandedBeforeDrag || _handPresenter == null) return;

            // Hovering over a legal target tile always keeps the hand collapsed so nearby tiles stay easy to drop on.
            if (_dragHoveredTileView != null)
            {
                _dragHasLeftHand = true;
                _dragReturnedToHand = false;
                _handPresenter.SetExpanded(false);
                return;
            }

            var withinReturnHorizontal = !_hasDragReturnHorizontalBounds ||
                (screenPosition.x >= _dragReturnHorizontalBounds.x && screenPosition.x <= _dragReturnHorizontalBounds.y);
            var screenHeight = Mathf.Max(1f, Screen.height);
            var returnHeight = screenHeight * Mathf.Clamp(_dragReturnZoneHeightRatio, 0.05f, 0.5f);
            var exitHeight = screenHeight * Mathf.Clamp(_dragReturnZoneHeightRatio + _dragReturnZoneExitMarginRatio, 0.05f, 0.65f);

            if (_dragReturnedToHand)
            {
                if (!withinReturnHorizontal || screenPosition.y > exitHeight)
                {
                    _dragHasLeftHand = true;
                    _dragReturnedToHand = false;
                    _handPresenter.SetExpanded(false);
                }
                else
                {
                    _dragHoveredTileView = null;
                }
                return;
            }

            if (!withinReturnHorizontal || screenPosition.y > returnHeight)
            {
                _dragHasLeftHand = true;
                _dragReturnedToHand = false;
                _handPresenter.SetExpanded(false);
            }
            else if (_dragHasLeftHand)
            {
                _dragReturnedToHand = true;
                _handPresenter.SetExpanded(true);
                _dragHoveredTileView = null;
            }
        }

        private void HandleHandCardDragCancelled(HandCardView handCardView)
        {
            if (!_isDraggingCard || handCardView == null || handCardView.SlotIndex != _draggedSlotIndex) return;
            if (_selectedSlotIndex == _draggedSlotIndex &&
                _selectedHandCardRuntimeId == _draggedHandCardRuntimeId)
            {
                ClearCardSelection();
                _battleBootstrapper?.NotifyIntroSelectionCancelled();
            }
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
            var enteredDeployTargetSelection = false;
            _isSubmittingHandCardDrop = true;

            try
            {
                var cardId = _draggedCardId;
                var battleState = _battleBootstrapper?.CurrentBattleState;
                if (IsBlockedByBattleState(battleState))
                {
                    restoreExpandedHand = false;
                    ClearCardSelection();
                    _interactionStatus = string.Empty;
                    return;
                }

                HandleScreenSizeChangedDuringDrag(Screen.width, Screen.height);
                UpdateDraggedHandExpansion(screenPosition);
                if (_dragReturnedToHand)
                {
                    ClearCardSelection();
                    _battleBootstrapper?.NotifyIntroSelectionCancelled();
                    _interactionStatus = string.Empty;
                    return;
                }
                var hoveredTileView = ResolveLegalDragHoverTile(screenPosition);
                var dragReleasedUpwardEnough = screenPosition.y - _dragStartScreenPosition.y >= _selfCastDragReleaseThreshold;

                if (hoveredTileView != null && CanCardUseOnTile(battleState, cardId, hoveredTileView))
                {
                    var resolvedTargetCoord = ResolveCardTargetCoord(cardId, hoveredTileView);
                    if (TryBeginDeployTargetSelection(
                            battleState,
                            cardId,
                            _draggedHandCardRuntimeId,
                            _draggedSlotIndex,
                            hoveredTileView.OwnerId,
                            resolvedTargetCoord))
                    {
                        enteredDeployTargetSelection = true;
                        return;
                    }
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
                    usedCard = _battleBootstrapper.TryCastPlayerPersistentSpell(
                        cardId,
                        _draggedHandCardRuntimeId,
                        out var message);
                    _interactionStatus = message;

                    ClearCardSelection();
                    return;
                }

                ClearCardSelection();
                _battleBootstrapper?.NotifyIntroSelectionCancelled();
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
                if (restoreExpandedHand && !enteredDeployTargetSelection) _handPresenter?.SetExpanded(!usedCard);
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
                label.font = ResolveKoreanFont();
                label.fontStyle = FontStyle.Bold;
                label.fontSize = 26;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 12;
                label.resizeTextMaxSize = 28;
                label.alignment = TextAnchor.MiddleCenter;
                label.color = Color.white;
                label.raycastTarget = false;
            }
            var activeLabel = _activeEffectButton.GetComponentInChildren<Text>(true);
            if (activeLabel != null) activeLabel.text = After333Localization.T("battle.active_button");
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
                !_isDraggingCard && string.IsNullOrWhiteSpace(_selectedCardId) &&
                ActiveEffectService.CanOfferActivation(state, PlayerId.Player, _activeEffectTile.Coord) &&
                state.PlayerBoard.GetOccupant(_activeEffectTile.Coord)?.RuntimeId == _activeEffectRuntimeId;
            if (!valid) { HideActiveEffectButton(); return; }
            _activeEffectButton.interactable = true;
            _activeEffectButton.transform.SetAsLastSibling();
        }

        private Canvas ResolveBattleUiCanvas()
        {
            Canvas canvas = null;
            if (_boardPresenter?.PlayerTileViews != null)
            {
                for (var i = 0; i < _boardPresenter.PlayerTileViews.Length && canvas == null; i++)
                {
                    var tile = _boardPresenter.PlayerTileViews[i];
                    if (tile != null) canvas = tile.GetComponentInParent<Canvas>();
                }
            }

            if (canvas == null && _boardPresenter?.AITileViews != null)
            {
                for (var i = 0; i < _boardPresenter.AITileViews.Length && canvas == null; i++)
                {
                    var tile = _boardPresenter.AITileViews[i];
                    if (tile != null) canvas = tile.GetComponentInParent<Canvas>();
                }
            }

            if (canvas == null && _boardPresenter != null) canvas = _boardPresenter.GetComponentInParent<Canvas>();
            if (canvas == null) canvas = GetComponentInParent<Canvas>();
            if (canvas == null && _handPresenter != null) canvas = _handPresenter.GetComponentInParent<Canvas>();
            if (canvas == null && _battleBootstrapper?.EndTurnButtonRect != null)
                canvas = _battleBootstrapper.EndTurnButtonRect.GetComponentInParent<Canvas>();
            return canvas != null && canvas.rootCanvas != null ? canvas.rootCanvas : canvas;
        }

        private BattleTargetSelectionBannerView EnsureTargetSelectionBanner()
        {
            if (_targetSelectionBanner != null)
            {
                return _targetSelectionBanner;
            }

            var rootCanvas = ResolveBattleUiCanvas();
            if (rootCanvas == null)
            {
                return null;
            }

            _targetSelectionBanner = BattleTargetSelectionBannerView.Create(rootCanvas.transform, _boardPresenter);
            return _targetSelectionBanner;
        }

        private void SyncTargetSelectionBanner()
        {
            if (_isDeployTargetSelectionMode)
            {
                string fallbackName = null;
                if (_battleBootstrapper != null &&
                    _battleBootstrapper.TryGetCardDefinition(_pendingDeployCardId, out var def) &&
                    def != null)
                {
                    fallbackName = def.DisplayName;
                }

                EnsureTargetSelectionBanner()?.Show(BattleTargetSelectionKind.Deploy, _pendingDeployCardId, fallbackName);
                return;
            }

            if (_isActiveEffectTargetSelectionMode)
            {
                string fallbackName = null;
                if (_battleBootstrapper != null &&
                    _battleBootstrapper.TryGetCardDefinition(_pendingActiveEffectCardId, out var def) &&
                    def != null)
                {
                    fallbackName = def.DisplayName;
                }

                EnsureTargetSelectionBanner()?.Show(BattleTargetSelectionKind.Active, _pendingActiveEffectCardId, fallbackName);
                return;
            }

            _targetSelectionBanner?.Hide();
        }

        private void ClearActiveEffectTargetSelection()
        {
            _isActiveEffectTargetSelectionMode = false;
            _pendingActiveEffectSourceCoord = default;
            _pendingActiveEffectRuntimeId = string.Empty;
            _pendingActiveEffectCardId = string.Empty;
            if (!_isDeployTargetSelectionMode)
            {
                _targetSelectionBanner?.Hide();
            }
        }

        private void ClearDeployTargetSelection()
        {
            _isDeployTargetSelectionMode = false;
            _pendingDeployCardId = string.Empty;
            _pendingDeployHandCardRuntimeId = string.Empty;
            _pendingDeploySlotIndex = -1;
            _pendingDeploySummonCoord = default;
            if (!_isActiveEffectTargetSelectionMode)
            {
                _targetSelectionBanner?.Hide();
            }
        }

        private bool TryBeginDeployTargetSelection(
            BattleState battleState,
            string cardId,
            string handCardRuntimeId,
            int slotIndex,
            PlayerId summonOwnerId,
            TileCoord summonCoord)
        {
            if (battleState == null || _battleBootstrapper == null ||
                summonOwnerId != PlayerId.Player ||
                !DeployRules.RequiresTargetSelection(cardId) ||
                !DeployRules.HasAnyLegalTarget(battleState, PlayerId.Player, cardId))
            {
                return false;
            }

            if (!_battleBootstrapper.TryGetCardDefinition(cardId, out var definition) ||
                definition == null ||
                !battleState.Player.Resources.CanAfford(definition.Cost))
            {
                return false;
            }

            var isWeaponDeploy = definition is WeaponSpellCardDefinition;
            if (isWeaponDeploy)
            {
                if (!WeaponRules.IsLegalTarget(battleState, PlayerId.Player, summonOwnerId, summonCoord))
                {
                    return false;
                }
            }
            else if ((definition.CardType != CardType.Unit && definition.CardType != CardType.Building) ||
                     battleState.PlayerBoard?.GetOccupant(summonCoord) != null)
            {
                return false;
            }

            HideActiveEffectButton();
            ClearActiveEffectTargetSelection();
            ClearUnitSelection();
            _isDeployTargetSelectionMode = true;
            _pendingDeployCardId = cardId;
            _pendingDeployHandCardRuntimeId = handCardRuntimeId ?? string.Empty;
            _pendingDeploySlotIndex = slotIndex;
            _pendingDeploySummonCoord = summonCoord;
            _handPresenter?.SetExpanded(false);
            _interactionStatus = BattleTargetSelectionBannerView.ResolveBody(BattleTargetSelectionKind.Deploy, cardId);
            SyncTargetSelectionBanner();
            RefreshHighlights();
            return true;
        }

        private void HighlightDeployTargets(BattleState battleState)
        {
            if (_boardPresenter == null || battleState == null)
            {
                return;
            }

            if (_boardPresenter.PlayerTileViews != null)
            {
                foreach (var tileView in _boardPresenter.PlayerTileViews)
                {
                    if (tileView == null) continue;
                    if (tileView.Coord == _pendingDeploySummonCoord)
                    {
                        tileView.SetHighlight(BattleHighlightState.Selected);
                        continue;
                    }

                    if (DeployRules.IsLegalTarget(battleState, PlayerId.Player, _pendingDeployCardId, PlayerId.Player, tileView.Coord))
                    {
                        tileView.SetHighlight(BattleHighlightState.SpellTarget);
                    }
                }
            }

            if (_boardPresenter.AITileViews != null)
            {
                foreach (var tileView in _boardPresenter.AITileViews)
                {
                    if (tileView == null) continue;
                    if (DeployRules.IsLegalTarget(battleState, PlayerId.Player, _pendingDeployCardId, PlayerId.AI, tileView.Coord))
                    {
                        tileView.SetHighlight(BattleHighlightState.SpellTarget);
                    }
                }
            }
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
                _pendingActiveEffectCardId = occupant?.CardId ?? string.Empty;
                _interactionStatus = BattleTargetSelectionBannerView.ResolveBody(
                    BattleTargetSelectionKind.Active,
                    _pendingActiveEffectCardId);
                SyncTargetSelectionBanner();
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
            ClearDeployTargetSelection();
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
                if (tileView.OwnerId == PlayerId.Player &&
                    _battleBootstrapper.CurrentBattleState?.PlayerBoard?.GetOccupant(tileView.Coord) != null)
                    ShowActionBlockedReason(_battleBootstrapper.DescribeBlockedInput());
                return;
            }

            if (_battleBootstrapper.CurrentBattleState?.Phase == PhaseType.Mulligan)
            {
                _interactionStatus = After333Localization.T("battle.input_confirm_mulligan_first");
                return;
            }

            HideActiveEffectButton();
            if (_isDeployTargetSelectionMode)
            {
                var deployBattleState = _battleBootstrapper.CurrentBattleState;
                if (DeployRules.IsLegalTarget(
                        deployBattleState,
                        PlayerId.Player,
                        _pendingDeployCardId,
                        tileView.OwnerId,
                        tileView.Coord))
                {
                    var cardId = _pendingDeployCardId;
                    var runtimeId = _pendingDeployHandCardRuntimeId;
                    var summonCoord = _pendingDeploySummonCoord;
                    ClearDeployTargetSelection();
                    ClearCardSelection();
                    _battleBootstrapper.TryUsePlayerCardOnTile(
                        cardId,
                        runtimeId,
                        PlayerId.Player,
                        summonCoord,
                        hasDeployTarget: true,
                        deployTargetOwnerId: tileView.OwnerId,
                        deployTargetCoord: tileView.Coord,
                        out _interactionStatus);
                    RefreshHighlights();
                    return;
                }

                ClearDeployTargetSelection();
                ClearCardSelection();
                _interactionStatus = After333Localization.T("battle.deploy_cancelled");
                RefreshHighlights();
                return;
            }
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
                _interactionStatus = After333Localization.T("battle.giga_cancelled");
                RefreshHighlights();
                return;
            }

            if (!_hasSelectedUnit && string.IsNullOrWhiteSpace(_selectedCardId) &&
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
                            ShowActionBlockedReason(BattleActionBlockReasons.DescribeOccupant(playerOccupant));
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

                var resolvedTapCoord = ResolveCardTargetCoord(selectedCardId, tileView);
                if (TryBeginDeployTargetSelection(
                        selectedBattleState,
                        selectedCardId,
                        _selectedHandCardRuntimeId,
                        _selectedSlotIndex,
                        tileView.OwnerId,
                        resolvedTapCoord))
                {
                    return;
                }

                var wasPlayed = _battleBootstrapper.TryUsePlayerCardOnTile(
                    selectedCardId,
                    _selectedHandCardRuntimeId,
                    tileView.OwnerId,
                    resolvedTapCoord,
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
                    ShowActionBlockedReason(BattleActionBlockReasons.DescribeOccupant(occupant));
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
                _battleBootstrapper?.NotifyIntroSelectionCancelled();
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

                    ClearUnitSelection();
                    _interactionStatus = "This occupant cannot currently move or attack.";
                    ShowActionBlockedReason(BattleActionBlockReasons.DescribeOccupant(occupant));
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

            if (definition is WeaponSpellCardDefinition)
            {
                return WeaponRules.IsLegalTarget(battleState, PlayerId.Player, occupant.OwnerId, occupant.Position);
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
            _battleBootstrapper?.NotifyIntroUnitSelected(coord);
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
            if (_isDeployTargetSelectionMode)
            {
                ClearDeployTargetSelection();
                ClearCardSelection();
                _interactionStatus = After333Localization.T("battle.deploy_cancelled");
                RefreshHighlights();
                return;
            }

            if (_isActiveEffectTargetSelectionMode)
            {
                ClearActiveEffectTargetSelection();
                _interactionStatus = After333Localization.T("battle.giga_cancelled");
                RefreshHighlights();
                return;
            }

            if (sourceTile == null ||
                sourceTile.OwnerId != PlayerId.Player ||
                _isDraggingCard ||
                _battleBootstrapper == null)
            {
                return;
            }

            var battleState = _battleBootstrapper.CurrentBattleState;
            var draggedOccupant = battleState?.PlayerBoard?.GetOccupant(sourceTile.Coord);
            if (_battleBootstrapper.IsBusy)
            {
                if (draggedOccupant != null) ShowActionBlockedReason(_battleBootstrapper.DescribeBlockedInput());
                return;
            }

            if (!TryGetUnitDragSource(battleState, sourceTile.Coord, out _))
            {
                if (draggedOccupant != null && battleState.Phase == PhaseType.Main &&
                    battleState.ActivePlayerId == PlayerId.Player)
                    ShowActionBlockedReason(BattleActionBlockReasons.DescribeOccupant(draggedOccupant));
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

            if (_dragHoveredAttackTileView != null &&
                _dragHoveredAttackTileView.OwnerId == PlayerId.AI &&
                CanOccupantAttack(source) &&
                BattlePiercingPreviewResolver.TryResolveSecondaryTarget(
                    battleState,
                    source,
                    _dragHoveredAttackTileView.Coord,
                    out var piercingCoord,
                    out _))
            {
                FindTileView(_boardPresenter.AITileViews, piercingCoord)
                    ?.SetHighlight(BattleHighlightState.PiercingSecondaryTarget);
            }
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

                    if (definition is WeaponSpellCardDefinition)
                    {
                        return WeaponRules.IsLegalTarget(battleState, PlayerId.Player, tileView.OwnerId, tileView.Coord);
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

                    // Earthquake, Meteor, Flashbang and EMP hit the whole enemy field but take no target: like Power Bank
                    // they are cast only by dragging up, and no enemy tile lights up for them (user 2026-12-19, CC-20261219-16).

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

            // Targetless spells share classification with the cast path and its automatic blue-shard VFX.
            return SpellCardUseRules.IsUntargeted(definition);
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
                return After333Localization.T("battle.rule_own_main_phase_only");
            }

            if (string.IsNullOrWhiteSpace(cardId))
            {
                return After333Localization.T("battle.no_card_selected");
            }

            if (!battleState.Player.Hand.Contains(cardId))
            {
                return After333Localization.T("battle.rule_card_not_in_hand");
            }

            if (!_battleBootstrapper.TryGetCardDefinition(cardId, out var definition) || definition == null)
            {
                return $"Card '{cardId}' definition was not found.";
            }

            if (!battleState.Player.Resources.CanAfford(definition.Cost))
            {
                return After333Localization.T("battle.rule_not_enough_resources");
            }

            if (!IsCardBoardConditionMet(battleState, definition))
            {
                if (IsGuDefinition(definition))
                {
                    return GuRules.TryFindDestination(battleState, PlayerId.Player, out _)
                        ? After333Localization.T("battle.gu_no_target")
                        : After333Localization.T("battle.rule_gu_needs_empty_tile");
                }

                if (IsHuanShuDefinition(definition))
                {
                    return After333Localization.T("battle.huanshu_no_target");
                }

                if (IsFrostStormDefinition(definition))
                {
                    return After333Localization.T("battle.rule_frost_storm_needs_empty_tile");
                }

                if (IsSupereruptionDefinition(definition))
                {
                    return After333Localization.T("battle.rule_supereruption_needs_empty_tile");
                }

                if (definition.HasTrap) return HasDuplicateTrap(battleState, definition.CardId)
                    ? After333Localization.T("battle.trap_duplicate") : After333Localization.T("battle.rule_master_not_alive");

                return After333Localization.T("battle.card_unusable");
            }

            if (definition.HasTrap) return After333Localization.T("battle.trap_drag_hint");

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

            if (definition is WeaponSpellCardDefinition)
                return battleState?.Player.Master != null &&
                       WeaponRules.IsLegalTarget(battleState, PlayerId.Player, PlayerId.Player, battleState.Player.Master.Position);

            if (IsGuDefinition(definition))
            {
                return GuRules.CanCast(battleState, PlayerId.Player);
            }

            if (IsFrostStormDefinition(definition))
            {
                return FrostStormRules.CanCast(battleState, PlayerId.Player);
            }

            if (IsSupereruptionDefinition(definition))
            {
                return SupereruptionRules.CanCast(battleState, PlayerId.Player);
            }

            if (IsMayhemDefinition(definition))
            {
                return MayhemRules.CanCast(battleState);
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

        private static bool IsGuDefinition(CardDefinition definition)
        {
            return definition is ScriptedSpellCardDefinition scriptedSpell &&
                   string.Equals(scriptedSpell.EffectId, GuRules.EffectId, StringComparison.Ordinal);
        }

        private static bool IsFrostStormDefinition(CardDefinition definition)
        {
            return definition is ScriptedSpellCardDefinition scriptedSpell &&
                   string.Equals(scriptedSpell.EffectId, FrostStormRules.EffectId, StringComparison.Ordinal);
        }

        private static bool IsSupereruptionDefinition(CardDefinition definition)
        {
            return definition is ScriptedSpellCardDefinition scriptedSpell &&
                   string.Equals(scriptedSpell.EffectId, SupereruptionRules.EffectId, StringComparison.Ordinal);
        }

        private static bool IsMayhemDefinition(CardDefinition definition)
        {
            return definition is ScriptedSpellCardDefinition scriptedSpell &&
                   string.Equals(scriptedSpell.EffectId, MayhemRules.EffectId, StringComparison.Ordinal);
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
                    case DisarmRules.EffectId:
                        isLegal = DisarmRules.IsLegalTarget(battleState, PlayerId.Player, targetOwnerId, targetCoord);
                        return true;
                    case PrimordialQiRules.EffectId:
                        isLegal = PrimordialQiRules.IsLegalTarget(battleState, PlayerId.Player, targetOwnerId, targetCoord);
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

        private static Font ResolveKoreanFont()
        {
#if UNITY_EDITOR
            var editorFont = AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/TextMesh Pro/Fonts/Noto_Sans_KR/static/NotoSansKR-Bold.ttf");
            if (editorFont != null)
            {
                return editorFont;
            }
#endif
            if (s_koreanFont != null)
            {
                return s_koreanFont;
            }

            try
            {
                s_koreanFont = Font.CreateDynamicFontFromOSFont(KoreanFontCandidates, 42);
            }
            catch
            {
                s_koreanFont = null;
            }

            return s_koreanFont != null
                ? s_koreanFont
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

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
                return After333Localization.T("battle.trap_drag_hint");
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
