namespace Project333.Runtime.Presentation.Battle
{
    public sealed partial class BattleBootstrapper
    {
        private int _lastTurnTimerTickSecond = int.MaxValue;
        public int IdleTurnNoticeCount { get; private set; }

        // CC-20261219-06: the player's own turn ended because time ran out. The 10-second idle turns themselves
        // show no notice (user 2026-12-19): the shorter timer and its last-10-seconds warning speak for themselves.
        private void ShowLocalTurnTimedOutNotice()
        {
            if (_tutorialBattleEntry) return;
            IdleTurnNoticeCount++;
            ShowOnlineStatusToast(Project333.Runtime.Presentation.Localization.After333Localization.T("battle.turn_timed_out"));
        }

        public int TurnTimerTickCount { get; private set; }

        // CC-20261218-05: one tick per second while the player's own turn is in its danger window (last 10 s,
        // the same window that turns the timer red). Mulligan and the opponent's turn stay silent.
        private void ApplyTurnTimerTick(bool isMulligan, bool isLocalPlayerTurn, int remainingSeconds)
        {
            var inWindow = !isMulligan && isLocalPlayerTurn && !_tutorialBattleEntry &&
                remainingSeconds >= 1 && remainingSeconds <= UnityEngine.Mathf.Max(0, _onlineTurnTimerDangerThresholdSeconds);
            if (!inWindow)
            {
                if (isMulligan || !isLocalPlayerTurn || remainingSeconds > _onlineTurnTimerDangerThresholdSeconds)
                    _lastTurnTimerTickSecond = int.MaxValue;
                return;
            }

            if (remainingSeconds >= _lastTurnTimerTickSecond) return;
            _lastTurnTimerTickSecond = remainingSeconds;
            TurnTimerTickCount++;
            _battleScreenPresenter?.PlayTurnTimerTick();
        }
    }
}
