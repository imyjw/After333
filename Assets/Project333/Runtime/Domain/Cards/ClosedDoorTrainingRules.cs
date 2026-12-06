namespace Project333.Runtime.Domain.Cards
{
    // 폐관수련, user-confirmed 2026-11-23: Murim Common spell, Qi 3, no target, no upgrade, draft On,
    // rewards Off. From the cast, the caster's Master cannot attack, counterattack or move (swaps
    // included) until 7 turn ends of either player have passed. While active, the caster gains Qi +2 at
    // the start of each of its own turns (3 times when cast in the caster's own turn). Cannot be cast
    // again while active. Stored on the Master as a turn-end counter, like Stun.
    public static class ClosedDoorTrainingRules
    {
        public const string CardId = "ClosedDoorTraining";
        public const string DisplayName = "폐관수련";
        public const string EffectId = "closed_door_training";
        public const int QiCost = 3;
        public const int TurnEnds = 7;
        public const int TurnStartQiGain = 2;
        public const string EffectText = "7턴동안 내 마스터가 행동(공격,반격,이동) 불가능 되고, 생산:기+2";
        public const string StatusTitle = "폐관수련";

        // User decision 2026-12-04: ClosedDoorTraining progress uses elapsed turn ends out of 7
        // ("(elapsed/7)", 1/7..7/7 on every turn end; own-turn-start Qi+2 lines show 2/7, 4/7, 6/7).
        public static bool TryGetTurnEndsProgress(int turnEndsRemaining, out int turnEndsElapsed)
        {
            return Project333.Runtime.Domain.Battle.TriggerProgress.TryResolve(
                TurnEnds, turnEndsRemaining, out turnEndsElapsed);
        }

        public static string DescribeStatus(int turnEndsRemaining) =>
            $"공격·반격·이동 불가, 내 턴 시작 시 기+{TurnStartQiGain} (남은 턴 {turnEndsRemaining})";
    }
}
