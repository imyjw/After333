using UnityEngine;

namespace Project333.Runtime.Presentation.Battle
{
    // Refused actions used to fail silently (user 2026-12-18, CC-20261218-04): tapping or dragging an own
    // occupant that cannot act, or acting on the opponent's turn or during an animation, now shows the reason
    // as the usual short toast. The same reason is not repeated within a short window, so repeated taps do not
    // restart it.
    public sealed partial class BattlePlayerInputController
    {
        public const float BlockedReasonRepeatSeconds = 1.5f;

        private string _lastBlockedReason;
        private float _lastBlockedReasonAt = float.NegativeInfinity;

        public string LastBlockedReason => _lastBlockedReason;

        private void ShowActionBlockedReason(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason) || _battleBootstrapper == null ||
                _battleBootstrapper.IsTutorialBattleEntry)
            {
                return;
            }

            var now = Time.unscaledTime;
            if (reason == _lastBlockedReason && now - _lastBlockedReasonAt < BlockedReasonRepeatSeconds) return;
            _lastBlockedReason = reason;
            _lastBlockedReasonAt = now;
            _interactionStatus = reason;
            _battleBootstrapper.ShowOnlineStatusToast(reason);
        }
    }
}
