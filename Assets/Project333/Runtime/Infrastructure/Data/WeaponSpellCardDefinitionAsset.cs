using System;
using Project333.Runtime.Domain.Cards;
using UnityEngine;

namespace Project333.Runtime.Infrastructure.Data
{
    [CreateAssetMenu(menuName = "Project333/Cards/Weapon Spell Card", fileName = "WeaponSpellCardDefinition")]
    public sealed class WeaponSpellCardDefinitionAsset : CardDefinitionAsset
    {
        [Header("Weapon")]
        [SerializeField] private AttackType _attackType = AttackType.Melee;
        [SerializeField] private DamageType _damageType = DamageType.Physical;
        [SerializeField] private int _attack = 10;
        [SerializeField] private int _durability = 2;
        [SerializeField] private int _sciencePowerUpkeep;
        [SerializeField] private bool _hasLifeSteal;
        [SerializeField] private bool _hasPurify;
        [SerializeField] private string _masterWeaponVisualId = string.Empty;

        public override bool HasWeapon => true;
        public AttackType AttackType => _attackType;
        public DamageType DamageType => _damageType;
        public int Attack => _attack;
        public int Durability => _durability;
        public int SciencePowerUpkeep => _sciencePowerUpkeep;
        public bool HasLifeSteal => _hasLifeSteal;
        public bool HasPurify => _hasPurify;
        public string MasterWeaponVisualId => string.IsNullOrWhiteSpace(_masterWeaponVisualId)
            ? CardId
            : _masterWeaponVisualId.Trim();

        public override string SpecialEffectText
        {
            get
            {
                var text = base.SpecialEffectText;
                return text.IndexOf(WeaponRules.KeywordKo, StringComparison.Ordinal) >= 0 ||
                       text.IndexOf(WeaponRules.KeywordEn, StringComparison.OrdinalIgnoreCase) >= 0
                    ? text
                    : string.IsNullOrWhiteSpace(text)
                        ? WeaponRules.KeywordKo
                        : text + Environment.NewLine + WeaponRules.KeywordKo;
            }
        }

        public override CardDefinition ToDefinition()
        {
            return new WeaponSpellCardDefinition(
                CardId,
                DisplayName,
                Cost.ToRuntime(),
                _attackType,
                _damageType,
                _attack,
                _durability,
                HasReplicate,
                _masterWeaponVisualId,
                _sciencePowerUpkeep,
                _hasLifeSteal,
                _hasPurify);
        }

        public void ConfigureWeaponForTests(
            AttackType attackType,
            DamageType damageType,
            int attack,
            int durability,
            string masterWeaponVisualId = null,
            int sciencePowerUpkeep = 0,
            bool hasLifeSteal = false,
            bool hasPurify = false)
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

            _attackType = attackType;
            _damageType = damageType;
            _attack = attack;
            _durability = durability;
            _masterWeaponVisualId = masterWeaponVisualId ?? string.Empty;
            _sciencePowerUpkeep = sciencePowerUpkeep;
            _hasLifeSteal = hasLifeSteal;
            _hasPurify = hasPurify;
        }
    }
}
