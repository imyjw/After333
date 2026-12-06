using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;

namespace Project333.Runtime.Infrastructure.Data
{
    // 트랩-반탄강기, user-confirmed 2026-11-23: Murim Uncommon free trap, activation Qi 2
    // (shortfall paid with battle Gold 1:1). When an enemy Unit/Master attacks one of my Units/Master,
    // the attack is canceled and the attacker takes Physical damage 30 (+1 per upgrade level, Lv.13 43).
    // Same trigger and cancellation contract as TrapMirrorField; one copy may be armed at a time.
    public static class ReboundingQiCardRules
    {
        public const string CardId = "ReboundingQi";
        public const string DisplayName = "트랩-반탄강기";
        public const int ActivationQiCost = 2;
        public const int BaseDamage = 30;
        public const string SpecialEffectText = "트랩(기2):상대방 유닛이 내 유닛을 공격할 때, 그 공격을 취소하고 물리 데미지를 입힌다.";

        public static TrapSpellCardDefinition CreateDefinition() => new TrapSpellCardDefinition(CardId, DisplayName,
            new ResourceSet(0, ActivationQiCost, 0, 0), TrapTriggerType.EnemyUnitAttacksUnit,
            TrapEffectType.CancelAttackAndDamageAttackerPhysical, damage: BaseDamage);
    }
}
