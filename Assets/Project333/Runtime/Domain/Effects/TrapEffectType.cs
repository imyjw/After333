namespace Project333.Runtime.Domain.Effects
{
    public enum TrapEffectType
    {
        None = 0,
        ReturnAttackerToHand = 1,
        ReflectAttackerAttackAsMagic = 2,
        DestroyAttacker = 3,
        DamageSummonedUnitPhysical = 4,
        // 트랩-반탄강기: cancel the accepted attack, then fixed Physical damage to the attacker.
        CancelAttackAndDamageAttackerPhysical = 5,
        // 트랩-진법: cancel the accepted attack on the trap owner's occupant and redirect it to a random occupant on the attacker's own board.
        RedirectAttackToRandomEnemyOccupant = 6,
    }
}
