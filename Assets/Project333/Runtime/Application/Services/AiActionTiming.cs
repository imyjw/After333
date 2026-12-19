using System;

namespace Project333.Runtime.Application.Services
{
    public static class AiActionTiming
    {
        public const double ActionPauseSeconds = 1.0;
        public const double CardPlayMinimumSeconds = 3.0;

        // CC-20261219-08: a server-AI card play is telegraphed first (its card back lifts, then a red arrow or the
        // summon tile glow); an attack shows its red arrow first. The server adds the same time to the
        // presentation estimate so the player's next turn timer is not shortened.
        public const double TelegraphLiftSeconds = 0.25;
        public const double TelegraphTargetSeconds = 0.35;

        public static double CalculateTelegraphSeconds(bool isAttack, bool isCardAction, bool hasTargetOrPlacement)
        {
            if (isAttack) return TelegraphTargetSeconds;
            if (!isCardAction) return 0;
            return TelegraphLiftSeconds + (hasTargetOrPlacement ? TelegraphTargetSeconds : 0);
        }

        public static double CalculatePostActionPauseSeconds(bool isCardPlay, double animationSeconds)
        {
            return isCardPlay
                ? Math.Max(ActionPauseSeconds, CardPlayMinimumSeconds - Math.Max(0, animationSeconds))
                : ActionPauseSeconds;
        }
    }
}
