namespace Project333.Runtime.Infrastructure.Data
{
    public readonly struct CardUpgradeCost
    {
        public CardUpgradeCost(
            int levelFrom,
            int levelTo,
            int requiredCopyCount,
            long requiredResourceGold,
            long requiredStardust = 0)
        {
            LevelFrom = levelFrom;
            LevelTo = levelTo;
            RequiredCopyCount = requiredCopyCount;
            RequiredResourceGold = requiredResourceGold;
            RequiredStardust = requiredStardust;
        }

        public int LevelFrom { get; }

        public int LevelTo { get; }

        public int RequiredCopyCount { get; }

        public long RequiredResourceGold { get; }

        // 2026-12-12 (CC-20261212-07): Stardust upgrade material.
        public long RequiredStardust { get; }
    }
}
