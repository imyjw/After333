using System.Collections.Generic;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Presentation.Battle
{
    public sealed partial class BattleBootstrapper
    {
        private readonly List<BattleCombatLogEntryDto> _combatLogPreviewEntries = new List<BattleCombatLogEntryDto>();
        private List<BattleCombatLogEntryDto> _pendingOnlineCombatLogEntries;
        private TutorialCombatLogRecorder _localAttackRecorder;
        private BattleState _localAttackLogBattle;

        public IReadOnlyList<BattleCombatLogEntryDto> CombatLogEntries => _combatLogPreviewEntries;
        public IReadOnlyList<string> CombatLogLines => _combatLogEntries;
        public bool HasPendingOnlineCombatLog => _pendingOnlineCombatLogEntries != null;
        public string ResolveCombatLogCardName(string cardId) => ResolveCombatLogCardDisplayName(cardId);
        public bool IsPowerUpkeepCard(string cardId)
        {
            if (string.IsNullOrWhiteSpace(cardId) || !TryGetCardDefinition(cardId, out var definition)) return false;
            if (definition is UnitCardDefinition unit) return unit.SciencePowerUpkeep > 0;
            if (definition is BuildingCardDefinition building) return building.SciencePowerUpkeep > 0;
            return false;
        }

        // User 2026-12-04 (#2): hold online combat log updates while attack/spell animations are playing
        // so lethal/damage entries never spoil the animation before it hits.
        internal void DeferOrApplyOnlineCombatLogEntries(IReadOnlyList<BattleCombatLogEntryDto> entries)
        {
            if (_isBusy || _presentationSequenceCoroutine != null || IsRedDragonOnlinePresentationPending)
            {
                _pendingOnlineCombatLogEntries = entries == null
                    ? new List<BattleCombatLogEntryDto>()
                    : new List<BattleCombatLogEntryDto>(entries);
                return;
            }

            _pendingOnlineCombatLogEntries = null;
            ReplaceCombatLogEntries(entries);
        }

        internal void FlushPendingOnlineCombatLogEntries()
        {
            if (_pendingOnlineCombatLogEntries == null) return;
            var pending = _pendingOnlineCombatLogEntries;
            _pendingOnlineCombatLogEntries = null;
            ReplaceCombatLogEntries(pending);
        }

        // User 2026-12-04 (AG-20261204-14): tapping a combat log row flashes the CURRENT live tile(s) of
        // every involved board occupant that is still alive (dead/missing occupants are skipped; if none are alive, nothing flashes).
        public int HighlightCombatLogOccupantTiles(int entryIndex)
        {
            if (entryIndex < 0 || entryIndex >= _combatLogPreviewEntries.Count) return 0;
            var entry = _combatLogPreviewEntries[entryIndex];
            if (entry == null) return 0;
            var ids = CombatLogCompactRowModel.CollectLocateRuntimeIds(entry);
            return HighlightCombatLogOccupants(ids);
        }

        public int HighlightCombatLogOccupants(IReadOnlyList<string> candidateRuntimeIds)
        {
            var battle = CurrentBattleState;
            if (battle == null || candidateRuntimeIds == null || candidateRuntimeIds.Count == 0) return 0;

            var matchedTiles = new List<TileTextView>(candidateRuntimeIds.Count);
            for (var i = 0; i < candidateRuntimeIds.Count; i++)
            {
                var runtimeId = candidateRuntimeIds[i];
                if (string.IsNullOrWhiteSpace(runtimeId)) continue;
                var tile = FindLiveTileTextViewByRuntimeId(battle, runtimeId);
                if (tile == null)
                {
                    // Skip occupants that are dead or no longer on the board.
                    continue;
                }

                if (!matchedTiles.Contains(tile))
                {
                    matchedTiles.Add(tile);
                }
            }

            for (var i = 0; i < matchedTiles.Count; i++)
            {
                matchedTiles[i].PlayCombatLogLocatePulse();
            }

            return matchedTiles.Count;
        }

        private TileTextView FindLiveTileTextViewByRuntimeId(BattleState battle, string runtimeId)
        {
            if (battle == null || string.IsNullOrWhiteSpace(runtimeId)) return null;

            Project333.Runtime.Domain.Cards.OccupantState liveOccupant = null;
            var liveOwner = PlayerId.Player;
            if (TryFindLiveOccupantOnBoard(battle.PlayerBoard, runtimeId, out liveOccupant))
            {
                liveOwner = PlayerId.Player;
            }
            else if (TryFindLiveOccupantOnBoard(battle.AIBoard, runtimeId, out liveOccupant))
            {
                liveOwner = PlayerId.AI;
            }
            else
            {
                return null;
            }

            var boardPresenter = _battleScreenPresenter == null ? null : _battleScreenPresenter.BoardPresenter;
            if (boardPresenter != null)
            {
                var tiles = liveOwner == PlayerId.Player ? boardPresenter.PlayerTileViews : boardPresenter.AITileViews;
                if (tiles != null)
                {
                    // Prefer the exact TileView currently presenting this live occupant's RuntimeId.
                    for (var i = 0; i < tiles.Length; i++)
                    {
                        var tv = tiles[i];
                        if (tv != null &&
                            tv.CurrentOccupant != null &&
                            tv.CurrentOccupant.IsAlive &&
                            string.Equals(tv.CurrentOccupant.RuntimeId, runtimeId, System.StringComparison.Ordinal))
                        {
                            var view = tv.GetComponent<TileTextView>();
                            if (view != null && view.isActiveAndEnabled) return view;
                        }
                    }
                }
            }

            var fallbackView = FindTileTextView(liveOwner, liveOccupant.Position);
            return fallbackView != null && fallbackView.isActiveAndEnabled ? fallbackView : null;
        }

        private static bool TryFindLiveOccupantOnBoard(
            Project333.Runtime.Domain.Board.BoardState board,
            string runtimeId,
            out Project333.Runtime.Domain.Cards.OccupantState found)
        {
            found = null;
            if (board == null) return false;
            foreach (var occupant in board.EnumerateOccupants())
            {
                if (occupant != null &&
                    occupant.IsAlive &&
                    string.Equals(occupant.RuntimeId, runtimeId, System.StringComparison.Ordinal))
                {
                    found = occupant;
                    return true;
                }
            }

            return false;
        }

        public bool TryGetCombatLogAttackPreview(int index, out BattleCombatLogEntryDto entry)
        {
            entry = index >= 0 && index < _combatLogPreviewEntries.Count ? _combatLogPreviewEntries[index] : null;
            return entry != null && entry.HasHoldPreview;
        }
        private void ResetCombatLogPreviews()
        {
            _combatLogPreviewEntries.Clear(); _pendingOnlineCombatLogEntries = null; _localAttackRecorder = null; _localAttackLogBattle = null;
        }
        private void EnsureLocalCombatLogCapture()
        {
            var battle = CurrentBattleState;
            if (_tutorialBattleEntry || _sendPlayerActionsToOnlineGateway || battle == null) return;
            if (!ReferenceEquals(_localAttackLogBattle, battle))
            {
                _localAttackLogBattle = battle;
                _localAttackRecorder = new TutorialCombatLogRecorder(battle, _cardDefinitionProvider);
            }
        }
        private void PrimeCombatLogAttack()
        {
            if (_tutorialBattleEntry) _tutorialCombatLog?.Rebase(CurrentBattleState);
            else { EnsureLocalCombatLogCapture(); _localAttackRecorder?.Rebase(CurrentBattleState); }
        }
        private BattleCombatLogEntryDto CaptureLocalCombatLogAttack()
        {
            EnsureLocalCombatLogCapture();
            if (_sendPlayerActionsToOnlineGateway || _localAttackRecorder == null) return null;
            BattleCombatLogEntryDto fallback = null;
            foreach (var record in _localAttackRecorder.Capture(CurrentBattleState))
            {
                if (record.EntryType == BattleCombatLogEntryType.Attack) return record;
                if (fallback == null && record.HasHoldPreview) fallback = record;
            }
            return fallback;
        }
    }
}
