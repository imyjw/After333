using Project333.Runtime.Application.Online;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Presentation.Battle
{
    // CC-20261219-11 (opponent intent phase 2): what this player is doing right now, handed to the bootstrapper
    // every frame; it sends only changes, at most a few a second, and only in a battle between two people.
    public sealed partial class BattlePlayerInputController
    {
        private void PublishLiveIntent()
        {
            if (_battleBootstrapper == null || !_battleBootstrapper.ShouldRelayLocalIntent) return;

            var kind = OpponentIntentKind.None;
            string handCardRuntimeId = null;
            TileCoord? sourceCoord = null;
            var targetOwnerId = PlayerId.Player;
            TileCoord? targetCoord = null;
            if (_isDraggingCard && !string.IsNullOrEmpty(_draggedHandCardRuntimeId))
            {
                kind = OpponentIntentKind.HandSelect;
                handCardRuntimeId = _draggedHandCardRuntimeId;
                // The arrow follows whatever tile is under the finger, legal or not, so the opponent cannot tell a
                // single-target spell from an area spell by where arrows appear (user 2026-12-19, CC-20261219-15).
                var underFinger = _dragReturnedToHand ? null : ResolveHoveredTileView(_dragCurrentScreenPosition, null);
                if (underFinger != null && _battleBootstrapper.IsAimableSpellCard(_draggedCardId))
                {
                    kind = OpponentIntentKind.HandAim;
                    targetOwnerId = underFinger.OwnerId;
                    targetCoord = underFinger.Coord;
                }
            }
            else if (!string.IsNullOrEmpty(_selectedHandCardRuntimeId))
            {
                kind = OpponentIntentKind.HandSelect;
                handCardRuntimeId = _selectedHandCardRuntimeId;
            }
            else if (_isDraggingUnitAttack && _dragHoveredAttackTileView != null)
            {
                kind = OpponentIntentKind.UnitAim;
                sourceCoord = _dragAttackSourceCoord;
                targetOwnerId = _dragHoveredAttackTileView.OwnerId;
                targetCoord = _dragHoveredAttackTileView.Coord;
            }
            else if (TileTextView.CurrentCardPreviewTile is TileView inspected && inspected != null)
            {
                kind = OpponentIntentKind.Inspect;
                targetOwnerId = inspected.OwnerId;
                targetCoord = inspected.Coord;
            }

            _battleBootstrapper.PublishLocalIntent(kind, handCardRuntimeId, sourceCoord, targetOwnerId, targetCoord);
        }
    }
}
