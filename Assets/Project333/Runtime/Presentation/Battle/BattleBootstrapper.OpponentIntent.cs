using System.Collections;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Presentation.Hand;
using UnityEngine;

namespace Project333.Runtime.Presentation.Battle
{
    // CC-20261219-08 (user 2026-12-19), opponent intent phase 1: a server-AI action is telegraphed before its
    // result. A card play lifts one of the AI's card backs (0.25 s), then a targeted spell points a red arrow at
    // its tile (0.35 s); summons, hidden traps and untargeted spells only lift (the summon tile glow was removed
    // by the user on 2026-12-19, CC-20261219-10).
    // An attack shows a red arrow from the attacker to its target (0.35 s) before the attacker moves.
    // Presentation only; the server adds the same time to its AI presentation estimate.
    public sealed partial class BattleBootstrapper
    {
        private DragAttackArrowView _opponentIntentArrow;

        public int OpponentTelegraphCount { get; private set; }
        public bool IsOpponentTelegraphShowing { get; private set; }

        // Only against the server AI: a person's intent will come live from the server in phase 2.
        private bool ShouldTelegraphOpponentActions =>
            UnityEngine.Application.isPlaying && !_tutorialBattleEntry && _sendPlayerActionsToOnlineGateway &&
            _onlineConnectionTester != null && _onlineConnectionTester.IsServerAiOpponent;

        private static float TelegraphLiftSeconds => (float)AiActionTiming.TelegraphLiftSeconds;
        private static float TelegraphTargetSeconds => (float)AiActionTiming.TelegraphTargetSeconds;

        private OpponentHandPresenter OpponentHandForIntent =>
            _battleScreenPresenter != null ? _battleScreenPresenter.OpponentHand : null;

        private IEnumerator TelegraphOpponentCardPlay(OpponentPlayedCardRevealRequest request)
        {
            OpponentTelegraphCount++;
            IsOpponentTelegraphShowing = true;
            var hand = OpponentHandForIntent;
            var slot = hand != null ? hand.BeginIntentLift() : -1;
            yield return new WaitForSecondsRealtime(TelegraphLiftSeconds);

            if (request.Telegraph == OpponentTelegraphKind.Target)
            {
                var tile = FindTileTextView(request.TelegraphTargetOwnerId, request.TelegraphTargetCoord);
                var tileView = tile != null ? tile.GetComponent<TileView>() : null;
                if (tileView != null)
                {
                    if (hand != null && hand.TryGetCardBackScreenPosition(slot, out var fromScreen))
                    {
                        EnsureOpponentIntentArrow()?.ShowOrUpdateFromScreen(
                            fromScreen, DragAttackArrowView.TileCenterScreenPosition(tileView), true);
                    }

                    yield return new WaitForSecondsRealtime(TelegraphTargetSeconds);
                }
            }

            HideOpponentIntent();
        }

        private IEnumerator TelegraphThenPlayAttack(AttackAnimationRequest request)
        {
            OpponentTelegraphCount++;
            IsOpponentTelegraphShowing = true;
            var attacker = FindTileTextView(request.AttackerOwnerId, request.AttackerCoord);
            var target = FindTileTextView(request.DefenderOwnerId, request.DeclaredTargetCoord);
            var attackerTile = attacker != null ? attacker.GetComponent<TileView>() : null;
            var targetTile = target != null ? target.GetComponent<TileView>() : null;
            if (attackerTile != null && targetTile != null)
            {
                EnsureOpponentIntentArrow()?.ShowOrUpdate(
                    attackerTile, DragAttackArrowView.TileCenterScreenPosition(targetTile), true);
                yield return new WaitForSecondsRealtime(TelegraphTargetSeconds);
            }

            HideOpponentIntent();
            yield return PlayAttackAnimationSequence(request);
        }

        private DragAttackArrowView EnsureOpponentIntentArrow()
        {
            if (_opponentIntentArrow != null) return _opponentIntentArrow;
            var arrowObject = new GameObject("OpponentIntentArrow", typeof(DragAttackArrowView));
            arrowObject.transform.SetParent(transform, false);
            _opponentIntentArrow = arrowObject.GetComponent<DragAttackArrowView>();
            return _opponentIntentArrow;
        }

        private void HideOpponentIntent()
        {
            IsOpponentTelegraphShowing = false;
            OpponentHandForIntent?.EndIntentLift();
            if (_opponentIntentArrow != null) _opponentIntentArrow.Hide();
        }
    }
}
