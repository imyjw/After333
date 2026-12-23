using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    /// <summary>
    /// Shared rules and constants for Master Weapon spell cards (user decision 2026-12-21).
    /// </summary>
    public static class WeaponRules
    {
        public const string KeywordKo = "무기";
        public const string KeywordEn = "Weapon";
        public const string MasterWeaponVisualKeyPrefix = "MasterWeapon_";

        public const string TooltipDescriptionKo =
            "내 마스터에게 장착 가능합니다. 장착한 동안 무기의 공격력만큼 공격력을 얻고, 무기의 공격 유형에 따라 마스터의 공격 유형이 바뀝니다. 내구도만큼 공격·반격하면 무기가 파괴됩니다. 무기는 하나만 장착할 수 있습니다.";

        public const string TooltipDescriptionEn =
            "Can be equipped to your Master. While equipped, your Master gains the weapon's ATK and uses the weapon's attack type and damage type. Breaks after attacking or counterattacking a number of times equal to its Durability. Only one weapon can be equipped at a time.";

        public static string FormatWeaponPowerUpkeepTooltipKo(int powerUpkeep)
        {
            return $"내 턴 시작 시 {powerUpkeep}의 전력을 지불해야한다. 지불하지 못하면 장착 중인 무기가 파괴된다.";
        }

        public static string FormatWeaponPowerUpkeepTooltipEn(int powerUpkeep)
        {
            return $"At the start of your turn, pay {powerUpkeep} Power. If unpaid, the equipped weapon is destroyed.";
        }

        public static bool IsUpgradeableWeaponCard(string cardId)
        {
            return string.Equals(cardId, LightsaberRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(cardId, DemonicSwordRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(cardId, HolySwordRules.CardId, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(cardId, NecronomiconRules.CardId, StringComparison.OrdinalIgnoreCase);
        }

        public static int ResolveAttack(string cardId, int baseAttack, int upgradeLevel)
        {
            return IsUpgradeableWeaponCard(cardId)
                ? SpellUpgradeRules.ApplyLevelBonus(baseAttack, upgradeLevel)
                : baseAttack;
        }

        public static string GetMasterWeaponVisualKey(string weaponVisualOrCardId)
        {
            if (string.IsNullOrWhiteSpace(weaponVisualOrCardId))
            {
                return string.Empty;
            }

            return MasterWeaponVisualKeyPrefix + weaponVisualOrCardId.Trim();
        }

        public static bool IsSupportedAttackType(AttackType attackType)
        {
            return attackType == AttackType.Melee || attackType == AttackType.Ranged;
        }

        public static bool IsSupportedDamageType(DamageType damageType)
        {
            return damageType == DamageType.Physical ||
                   damageType == DamageType.Magic ||
                   damageType == DamageType.Fixed;
        }

        public static bool IsLegalTarget(
            BattleState battleState,
            PlayerId casterId,
            PlayerId targetOwnerId,
            TileCoord targetCoord)
        {
            if (battleState == null || targetOwnerId != casterId)
            {
                return false;
            }

            var target = battleState.GetBoard(targetOwnerId).GetOccupant(targetCoord);
            return target != null &&
                   target.Kind == OccupantKind.Master &&
                   target.IsAlive &&
                   target.CanBeAffected;
        }
    }
}
