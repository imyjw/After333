namespace Project333.Runtime.Domain.Draft
{
    // Deck-building offer reroll (user decision 2026-12-12, CC-20261212-01).
    // A run may replace its current three-card offer with a new random offer up to
    // MaxRerollsPerRun times. Free; the Legendary opening offer may be rerolled and
    // counts toward the same limit. The server decides and stores every reroll.
    public static class DraftRerollRules
    {
        public const int MaxRerollsPerRun = 3;

        public static int GetRemaining(int rerollsUsed, int rerollLimit)
        {
            if (rerollLimit <= 0)
            {
                return 0;
            }

            var used = rerollsUsed < 0 ? 0 : rerollsUsed;
            return used >= rerollLimit ? 0 : rerollLimit - used;
        }
    }
}
