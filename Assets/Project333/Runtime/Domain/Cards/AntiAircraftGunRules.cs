using System;

namespace Project333.Runtime.Domain.Cards
{
    // 대공포 (user spec 2026-11-24; HP updated 2026-11-28): science Common unit, power 3, ATK 20 / HP 30, ranged Physical, DEF 0/0,
    // cannot move, Robot (기계), no power upkeep. Effect: its ordinary attack deals 3x damage to a flying target.
    // The x3 multiplies the final mitigated packet (after defence and flying halving, before the critical
    // multiplier), decided by the attack's original target (a Shielder covering a flier absorbs the tripled
    // packet). Suppressed while the gun is Drained / Erased / Sealbound. Ranged units never counterattack.
    public static class AntiAircraftGunRules
    {
        public const string CardId = "AntiAircraftGun";
        public const string DisplayName = "대공포";
        public const string EffectText = "비행 소환물을 공격할 때 3배의 데미지를 입힌다.";
        public const string SpecialEffectText = "이동 불가";
        public const int PowerCost = 3;
        public const int BaseAttack = 20;
        public const int BaseHealth = 30;
        public const int PhysicalDefense = 0;
        public const int MagicDefense = 0;
        public const int FlyingDamageMultiplier = 3;

        public static bool IsAntiAircraftGun(OccupantState occupant)
        {
            return occupant != null &&
                   occupant.Kind == OccupantKind.Unit &&
                   string.Equals(occupant.CardId, CardId, StringComparison.Ordinal);
        }

        public static int GetDamageMultiplier(OccupantState attacker, OccupantState target)
        {
            return IsAntiAircraftGun(attacker) && !attacker.EffectsSuppressed &&
                   target != null && target.HasActiveFlying
                ? FlyingDamageMultiplier
                : 1;
        }
    }
}
