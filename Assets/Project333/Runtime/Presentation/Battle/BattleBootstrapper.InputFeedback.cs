using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Presentation.Localization;

namespace Project333.Runtime.Presentation.Battle
{
    public sealed partial class BattleBootstrapper
    {
        // Why input is locked right now (IsBusy), for the short notice shown when the player tries to act
        // (user 2026-12-18, CC-20261218-04). Null where no notice belongs: no battle, battle over, mulligan,
        // and the scripted tutorial battle.
        public string DescribeBlockedInput()
        {
            var state = CurrentBattleState;
            if (_tutorialBattleEntry || state == null || state.IsEnded || state.Phase == PhaseType.Mulligan) return null;
            if (state.ActivePlayerId != PlayerId.Player || state.Phase != PhaseType.Main || IsEndTurnInputLocked)
                return After333Localization.T("battle.rule_own_turn_only");
            return After333Localization.T("battle.blocked_presentation");
        }

        public bool IsTutorialBattleEntry => _tutorialBattleEntry;
    }
}
