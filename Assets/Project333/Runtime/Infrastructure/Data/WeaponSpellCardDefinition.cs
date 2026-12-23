using System;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;

namespace Project333.Runtime.Infrastructure.Data
{
    public sealed class WeaponSpellCardDefinition : SpellCardDefinition
    {
        public WeaponSpellCardDefinition(
            string cardId,
            string displayName,
            ResourceSet cost,
            AttackType attackType,
            DamageType damageType,
            int attack,
            int durability,
            bool hasReplicate = false,
            string masterWeaponVisualId = null,
            int sciencePowerUpkeep = 0,
            bool hasLifeSteal = false,
            bool hasPurify = false)
            : base(cardId, displayName, cost, hasReplicate: hasReplicate)
        {
            if (!WeaponRules.IsSupportedAttackType(attackType))
            {
                throw new ArgumentOutOfRangeException(nameof(attackType));
            }

            if (!WeaponRules.IsSupportedDamageType(damageType))
            {
                throw new ArgumentOutOfRangeException(nameof(damageType));
            }

            if (attack < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(attack));
            }

            if (durability <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(durability));
            }

            if (sciencePowerUpkeep < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sciencePowerUpkeep));
            }

            AttackType = attackType;
            DamageType = damageType;
            Attack = attack;
            Durability = durability;
            MasterWeaponVisualId = string.IsNullOrWhiteSpace(masterWeaponVisualId)
                ? cardId
                : masterWeaponVisualId.Trim();
            SciencePowerUpkeep = sciencePowerUpkeep;
            HasLifeSteal = hasLifeSteal;
            HasPurify = hasPurify;
        }

        public override bool HasWeapon => true;

        public AttackType AttackType { get; }

        public DamageType DamageType { get; }

        public int Attack { get; }

        public int Durability { get; }

        public string MasterWeaponVisualId { get; }

        public int SciencePowerUpkeep { get; }

        public bool HasLifeSteal { get; }

        public bool HasPurify { get; }
    }
}
