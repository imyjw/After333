namespace Project333.Runtime.Domain.Cards
{
    // 소생 (Revive), user-confirmed 2026-11-22: once per battle, a summon that dies or is destroyed
    // returns on its tile with HP 1, resetting buffs/debuffs like Phoenix and unable to attack
    // that turn. Its death effects (Legacy etc.) still resolve. Registered by CardId like Legacy,
    // so it survives cloning, online projection and persistence; only the used flag is stored.
    public static class ReviveRules
    {
        public const string SpecialEffectText = "소생";
        public const int RevivedHp = 1;
        public const string TooltipDescription =
            "전투 중 1번, 사망하거나 파괴되면 HP 1로 부활한다. 부활 시 버프와 상태이상이 초기화되고 그 턴에는 공격할 수 없다.";

        public static bool HasRevive(string cardId)
        {
            switch (cardId)
            {
                case "Skeleton":
                case "SkeletonArcher":
                    return true;
                default:
                    return false;
            }
        }
    }
}
