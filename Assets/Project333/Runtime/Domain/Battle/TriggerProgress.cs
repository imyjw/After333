namespace Project333.Runtime.Domain.Battle
{
    /// <summary>
    /// "(n/total)" progress of a fixed-count multi-trigger effect, derived from authoritative
    /// remaining counters (user decision 2026-12-03). Unknown totals (0) are never displayed.
    /// </summary>
    public static class TriggerProgress
    {
        public static bool TryResolve(int totalTriggers, int remainingAfterTrigger, out int triggerIndex)
        {
            triggerIndex = totalTriggers - remainingAfterTrigger;
            if (totalTriggers <= 0 || triggerIndex < 1 || triggerIndex > totalTriggers)
            {
                triggerIndex = 0;
                return false;
            }

            return true;
        }
    }
}
