using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;

namespace Project333.Runtime.Infrastructure.Data
{
    // 트랩-진법, user-confirmed 2026-11-27: Murim Uncommon free trap, activation Qi 4
    // (shortfall paid with battle Gold 1:1). When an enemy Unit/Master attacks any of my living
    // occupants (Unit/Master/Building) and at least one other affectable occupant exists on the
    // attacker's own board, the original attack is canceled and redirected to a uniformly random
    // occupant on the attacker's own board with ordinary combat (including melee counterattack).
    // Not upgradeable; draft enabled, random rewards disabled; one copy may be armed at a time.
    public static class IllusionArrayCardRules
    {
        public const string CardId = "IllusionArray";
        public const string DisplayName = "트랩-진법";
        public const int ActivationQiCost = 4;
        public const string SpecialEffectText = "트랩:상대 유닛이 공격 시 그 공격을 취소시키고 무작위 상대방 소환물을 공격하게 한다.";

        public static TrapSpellCardDefinition CreateDefinition() => new TrapSpellCardDefinition(CardId, DisplayName,
            new ResourceSet(0, ActivationQiCost, 0, 0), TrapTriggerType.EnemyUnitAttacksOccupant,
            TrapEffectType.RedirectAttackToRandomEnemyOccupant);
    }
}
