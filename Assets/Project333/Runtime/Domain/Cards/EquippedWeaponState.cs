using System;

namespace Project333.Runtime.Domain.Cards
{
    /// <summary>
    /// Tracks a weapon currently equipped on a Master occupant.
    /// Remains equipped across Silence (Erasure); removed only when durability reaches 0 or replaced.
    /// </summary>
    public sealed class EquippedWeaponState
    {
        public EquippedWeaponState(
            string cardId,
            int attackBonus,
            int durability,
            int maxDurability,
            AttackType attackType,
            DamageType damageType,
            int sciencePowerUpkeep = 0,
            bool grantsLifeSteal = false,
            bool grantsPurify = false)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                throw new ArgumentException("Weapon card id is required.", nameof(cardId));
            }

            if (attackBonus < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(attackBonus));
            }

            if (maxDurability <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxDurability));
            }

            if (durability < 0 || durability > maxDurability)
            {
                throw new ArgumentOutOfRangeException(nameof(durability));
            }

            if (!WeaponRules.IsSupportedAttackType(attackType))
            {
                throw new ArgumentOutOfRangeException(nameof(attackType));
            }

            if (!WeaponRules.IsSupportedDamageType(damageType))
            {
                throw new ArgumentOutOfRangeException(nameof(damageType));
            }

            if (sciencePowerUpkeep < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sciencePowerUpkeep));
            }

            CardId = cardId;
            AttackBonus = attackBonus;
            Durability = durability;
            MaxDurability = maxDurability;
            AttackType = attackType;
            DamageType = damageType;
            SciencePowerUpkeep = sciencePowerUpkeep;
            GrantsLifeSteal = grantsLifeSteal;
            GrantsPurify = grantsPurify;
        }

        public string CardId { get; }
        public int AttackBonus { get; }
        public int Durability { get; private set; }
        public int MaxDurability { get; }
        public AttackType AttackType { get; }
        public DamageType DamageType { get; }
        public int SciencePowerUpkeep { get; }
        public bool GrantsLifeSteal { get; }
        public bool GrantsPurify { get; }

        public int ConsumeOneDurability()
        {
            if (Durability > 0)
            {
                Durability -= 1;
            }

            return Durability;
        }

        public EquippedWeaponState Clone()
        {
            return new EquippedWeaponState(
                CardId,
                AttackBonus,
                Durability,
                MaxDurability,
                AttackType,
                DamageType,
                SciencePowerUpkeep,
                GrantsLifeSteal,
                GrantsPurify);
        }
    }
}
