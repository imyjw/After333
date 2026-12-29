using System.Text.RegularExpressions;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Application.Services
{
    public readonly struct CardStatDisplay
    {
        private CardStatDisplay(int attack, int hp, bool hasHp, bool isSpellPowerAmplified = false)
        {
            Attack = attack;
            Hp = hp;
            HasHp = hasHp;
            IsSpellPowerAmplified = isSpellPowerAmplified;
        }

        // The lower-left badge shows occupant attack or a spell's damage/effect magnitude.
        public int Attack { get; }
        public int Hp { get; }
        public bool HasHp { get; }
        public bool IsSpellPowerAmplified { get; }

        public static bool TryCreate(CardDefinition definition, int upgradeLevel,
            out CardStatDisplay stats, int spellPower = 0)
        {
            stats = default;
            switch (definition)
            {
                case UnitCardDefinition unit:
                    stats = new CardStatDisplay(
                        CardLevelStatRules.ApplyAttackBonus(unit.CardId, unit.Attack, upgradeLevel),
                        CardLevelStatRules.ApplyHpBonus(unit.CardId, unit.Health, upgradeLevel), true);
                    return true;
                case BuildingCardDefinition building:
                    stats = new CardStatDisplay(
                        CardLevelStatRules.ApplyAttackBonus(building.CardId, building.Attack, upgradeLevel),
                        CardLevelStatRules.ApplyHpBonus(building.CardId, building.Health, upgradeLevel), true);
                    return true;
                case WeaponSpellCardDefinition weapon:
                    // User decision 2026-12-21: weapon cards show Attack bottom-left and Durability bottom-right
                    // in the same position and size as Unit/Building Attack and HP.
                    stats = new CardStatDisplay(
                        WeaponRules.ResolveAttack(weapon.CardId, weapon.Attack, upgradeLevel),
                        weapon.Durability,
                        true);
                    return true;
                case ScriptedSpellCardDefinition spell when spell.CardId == DaehwandanCardRules.CardId &&
                    spell.EffectId == DaehwandanCardRules.EffectId:
                    stats = new CardStatDisplay(
                        DaehwandanCardRules.GetAttackBonus(spell.EffectAmount, upgradeLevel), 0, false);
                    return true;
                case ScriptedSpellCardDefinition spell when spell.CardId == BioEnhancerRules.CardId &&
                    spell.EffectId == BioEnhancerRules.EffectId:
                    stats = new CardStatDisplay(
                        BioEnhancerRules.GetAttackBonus(spell.EffectAmount, upgradeLevel), 0, false);
                    return true;
                case ScriptedSpellCardDefinition spell when spell.CardId == LifeInjectorRules.CardId &&
                    spell.EffectId == LifeInjectorRules.EffectId:
                    stats = new CardStatDisplay(
                        LifeInjectorRules.GetHealthBonus(spell.EffectAmount, upgradeLevel), 0, false);
                    return true;
                case ScriptedSpellCardDefinition spell when FastingPillRules.IsHealCard(spell.CardId, spell.EffectId):
                    stats = new CardStatDisplay(
                        HPPotionRules.GetHealAmount(spell.EffectAmount, upgradeLevel), 0, false);
                    return true;
                case ScriptedSpellCardDefinition spell when spell.CardId == ManaPotionRules.CardId &&
                    spell.EffectId == ManaPotionRules.EffectId:
                    stats = new CardStatDisplay(
                        ManaPotionRules.GetSpellPowerBonus(spell.EffectAmount, upgradeLevel), 0, false);
                    return true;
                case ScriptedSpellCardDefinition spell when spell.CardId == FrostStormRules.CardId &&
                    spell.EffectId == FrostStormRules.EffectId:
                    stats = new CardStatDisplay(
                        FrostStormRules.GetSummonedFrostLevel(spell.EffectAmount, upgradeLevel), 0, false);
                    return true;
                case ScriptedSpellCardDefinition spell when spell.CardId == SupereruptionRules.CardId &&
                    spell.EffectId == SupereruptionRules.EffectId:
                    stats = new CardStatDisplay(
                        SupereruptionRules.GetSummonedIgnisLevel(spell.EffectAmount, upgradeLevel), 0, false);
                    return true;
                case ScriptedSpellCardDefinition spell when spell.CardId == NanoMachineRules.CardId &&
                    spell.EffectId == NanoMachineRules.EffectId:
                    stats = new CardStatDisplay(
                        NanoMachineRules.GetHealAmount(spell.EffectAmount, upgradeLevel), 0, false);
                    return true;
                default:
                    if (!TryGetSpellDamage(definition, upgradeLevel, spellPower, out var damage, out var isSpellPowerAmplified))
                        return false;
                    stats = new CardStatDisplay(damage, 0, false, isSpellPowerAmplified);
                    return true;
            }
        }

        // Spell/trap cards only: the same wand-badge value a hand card shows (combat log previews, 2026-12-03).
        public static bool TryGetSpellBadge(CardDefinition definition, int upgradeLevel, int spellPower,
            out int value, out bool isSpellPowerAmplified)
        {
            value = 0;
            isSpellPowerAmplified = false;
            if (definition == null || definition is UnitCardDefinition || definition is BuildingCardDefinition ||
                definition is WeaponSpellCardDefinition ||
                !TryCreate(definition, upgradeLevel, out var stats, spellPower))
            {
                return false;
            }

            value = stats.Attack;
            isSpellPowerAmplified = stats.IsSpellPowerAmplified;
            return true;
        }

        public static bool TryGetSpellDamage(CardDefinition definition, int upgradeLevel,
            int spellPower, out int damage)
        {
            return TryGetSpellDamage(definition, upgradeLevel, spellPower, out damage, out _);
        }

        public static bool TryGetSpellDamage(CardDefinition definition, int upgradeLevel,
            int spellPower, out int damage, out bool isSpellPowerAmplified)
        {
            damage = 0;
            isSpellPowerAmplified = false;
            int baseDamage;
            DamageType damageType;
            switch (definition)
            {
                case DamageSpellCardDefinition spell when spell.DamageType != DamageType.None:
                    baseDamage = spell.Damage;
                    damageType = spell.DamageType;
                    break;
                case ScriptedSpellCardDefinition spell when spell.Damage > 0 && spell.DamageType != DamageType.None:
                    baseDamage = spell.Damage;
                    damageType = spell.DamageType;
                    break;
                case TrapSpellCardDefinition trap when trap.EffectType == Project333.Runtime.Domain.Effects.TrapEffectType.DamageSummonedUnitPhysical ||
                    trap.EffectType == Project333.Runtime.Domain.Effects.TrapEffectType.CancelAttackAndDamageAttackerPhysical:
                    baseDamage = trap.Damage;
                    damageType = DamageType.Physical;
                    break;
                default:
                    return false;
            }

            isSpellPowerAmplified = damageType == DamageType.Magic && spellPower > 0;
            damage = SpellPowerRules.AddBonus(
                CardLevelSpellRules.ApplyDamageBonus(baseDamage, upgradeLevel), damageType, spellPower);
            return true;
        }

        public static string GetEffectText(CardDefinition definition, string baseText, int upgradeLevel)
        {
            var powerConsumption = definition is UnitCardDefinition unit ? unit.SciencePowerUpkeep :
                definition is BuildingCardDefinition building ? building.SciencePowerUpkeep :
                definition is WeaponSpellCardDefinition weapon ? weapon.SciencePowerUpkeep : 0;
            if (powerConsumption > 0 && !string.IsNullOrEmpty(baseText))
            {
                // Server/native legacy metadata may still have the old upkeep name; don't rewrite cost sentences.
                baseText = Regex.Replace(baseText,
                    @"(^|(?<=[,\n]))([ \t]*)전력[ \t]*(?:소모[ \t]*:[ \t]*|-)[ \t]*[0-9]+[ \t]*(?=$|[,\r\n])",
                    "$2전력 소모:" + powerConsumption, RegexOptions.Multiline);
            }
            if (definition is DamageSpellCardDefinition damageSpell && damageSpell.DamageType != DamageType.None && !string.IsNullOrEmpty(baseText))
            {
                var leveledDamage = CardLevelSpellRules.ApplyDamageBonus(damageSpell.Damage, upgradeLevel);
                if (string.Equals(damageSpell.CardId, "firebolt", System.StringComparison.OrdinalIgnoreCase))
                    return $"대상 하나에게 마법 피해 {leveledDamage}";
                if (string.Equals(damageSpell.CardId, "RPG", System.StringComparison.OrdinalIgnoreCase))
                    return $"선택한 소환물에게 {leveledDamage} 물리 데미지를 입힌다.";
                return baseText.Replace(damageSpell.Damage.ToString(), leveledDamage.ToString());
            }
            if (definition is TrapSpellCardDefinition trap && !string.IsNullOrEmpty(baseText))
            {
                if (trap.CardId == SummonTrapCardRules.CardId &&
                    trap.EffectType == Project333.Runtime.Domain.Effects.TrapEffectType.DamageSummonedUnitPhysical)
                {
                    var trapDamage = CardLevelSpellRules.ApplyDamageBonus(trap.Damage, upgradeLevel);
                    return baseText.Replace("물리 데미지 " + trap.Damage, "물리 데미지 " + trapDamage);
                }
                if (trap.CardId == ReboundingQiCardRules.CardId &&
                    trap.EffectType == Project333.Runtime.Domain.Effects.TrapEffectType.CancelAttackAndDamageAttackerPhysical)
                {
                    var trapDamage = CardLevelSpellRules.ApplyDamageBonus(trap.Damage, upgradeLevel);
                    return $"트랩(기2): 상대방 유닛이 내 유닛을 공격할 때, 그 공격을 취소하고 {trapDamage} 물리 데미지를 입힌다.";
                }
            }
            if (definition is ScriptedSpellCardDefinition daehwandan && daehwandan.CardId == DaehwandanCardRules.CardId &&
                daehwandan.EffectId == DaehwandanCardRules.EffectId && !string.IsNullOrEmpty(baseText))
            {
                var bonus = DaehwandanCardRules.GetAttackBonus(daehwandan.EffectAmount, upgradeLevel);
                return $"사용 시 내 마스터의 공격력을 {bonus} 증가시킨다.";
            }
            if (definition is ScriptedSpellCardDefinition bioEnhancer && bioEnhancer.CardId == BioEnhancerRules.CardId &&
                bioEnhancer.EffectId == BioEnhancerRules.EffectId && !string.IsNullOrEmpty(baseText))
            {
                var bonus = BioEnhancerRules.GetAttackBonus(bioEnhancer.EffectAmount, upgradeLevel);
                return $"선택한 유닛(마스터 제외)의 공격력을 {bonus} 증가시킨다.";
            }
            if (definition is ScriptedSpellCardDefinition lifeInjector && lifeInjector.CardId == LifeInjectorRules.CardId &&
                lifeInjector.EffectId == LifeInjectorRules.EffectId && !string.IsNullOrEmpty(baseText))
            {
                var bonus = LifeInjectorRules.GetHealthBonus(lifeInjector.EffectAmount, upgradeLevel);
                return $"선택한 유닛의 최대 체력을 {bonus} 증가시킨다.";
            }
            if (definition is ScriptedSpellCardDefinition hpPotion &&
                FastingPillRules.IsHealCard(hpPotion.CardId, hpPotion.EffectId) && !string.IsNullOrEmpty(baseText))
            {
                return HPPotionRules.DescribeEffect(HPPotionRules.GetHealAmount(hpPotion.EffectAmount, upgradeLevel));
            }
            if (definition is ScriptedSpellCardDefinition manaPotion && manaPotion.CardId == ManaPotionRules.CardId &&
                manaPotion.EffectId == ManaPotionRules.EffectId && !string.IsNullOrEmpty(baseText))
            {
                return ManaPotionRules.DescribeEffect(
                    ManaPotionRules.GetSpellPowerBonus(manaPotion.EffectAmount, upgradeLevel));
            }
            if (definition is ScriptedSpellCardDefinition nanoMachine && nanoMachine.CardId == NanoMachineRules.CardId &&
                nanoMachine.EffectId == NanoMachineRules.EffectId && !string.IsNullOrEmpty(baseText))
            {
                var heal = NanoMachineRules.GetHealAmount(nanoMachine.EffectAmount, upgradeLevel);
                return $"선택한 유닛(마스터 제외)은 내 턴 종료 시 체력을 {heal} 회복한다.";
            }
            if (definition is ScriptedSpellCardDefinition manaShield && manaShield.CardId == ManaShieldRules.CardId &&
                manaShield.EffectId == ManaShieldRules.EffectId && !string.IsNullOrEmpty(baseText))
            {
                var bonus = ManaShieldRules.GetDefenseBonus(manaShield.EffectAmount, upgradeLevel);
                return baseText.Replace("영구적으로 " + manaShield.EffectAmount + " 증가", "영구적으로 " + bonus + " 증가");
            }
            if (definition is ScriptedSpellCardDefinition shield && shield.CardId == PlasmaShieldRules.CardId &&
                shield.EffectId == PlasmaShieldRules.EffectId && !string.IsNullOrEmpty(baseText))
            {
                var bonus = PlasmaShieldRules.GetDefenseBonus(shield.EffectAmount, upgradeLevel);
                return baseText.Replace("영구적으로 " + shield.EffectAmount + " 증가", "영구적으로 " + bonus + " 증가");
            }
            if (definition is ScriptedSpellCardDefinition firewall &&
                string.Equals(firewall.CardId, "Firewall", System.StringComparison.OrdinalIgnoreCase) &&
                string.Equals(firewall.EffectId, "firewall", System.StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(baseText))
            {
                var firewallDamage = CardLevelSpellRules.ApplyDamageBonus(firewall.Damage, upgradeLevel);
                return $"5×1 타일을 선택한다. 즉시 및 다음 2턴 시작 시, 선택한 타일에 {firewallDamage} 마법 데미지를 입힌다.";
            }
            if (definition is ScriptedSpellCardDefinition fireSpear && fireSpear.CardId == FireSpearRules.CardId &&
                fireSpear.EffectId == FireSpearRules.EffectId && !string.IsNullOrEmpty(baseText))
            {
                var fireSpearDamage = CardLevelSpellRules.ApplyDamageBonus(fireSpear.Damage, upgradeLevel);
                return $"선택한 대상이 속한 전장의 같은 열 소환물 모두에게 {fireSpearDamage} 마법 데미지를 입힌다.";
            }
            if (definition is ScriptedSpellCardDefinition timedBomb && timedBomb.CardId == TimedBombRules.CardId &&
                timedBomb.EffectId == TimedBombRules.EffectId && !string.IsNullOrEmpty(baseText))
            {
                var timedBombDamage = CardLevelSpellRules.ApplyDamageBonus(timedBomb.Damage, upgradeLevel);
                return baseText.Replace(timedBomb.Damage + " 물리 데미지", timedBombDamage + " 물리 데미지");
            }
            if (definition is ScriptedSpellCardDefinition bioBomb && bioBomb.CardId == BiochemicalBombRules.CardId &&
                bioBomb.EffectId == BiochemicalBombRules.EffectId && !string.IsNullOrEmpty(baseText))
            {
                var bioBombDamage = CardLevelSpellRules.ApplyDamageBonus(bioBomb.Damage, upgradeLevel);
                return baseText.Replace(bioBomb.Damage + " 고정 데미지", bioBombDamage + " 고정 데미지");
            }
            if (definition is ScriptedSpellCardDefinition wpGrenade && wpGrenade.CardId == WhitePhosphorusGrenadeRules.CardId &&
                wpGrenade.EffectId == WhitePhosphorusGrenadeRules.EffectId && !string.IsNullOrEmpty(baseText))
            {
                var wpDamage = CardLevelSpellRules.ApplyDamageBonus(wpGrenade.Damage, upgradeLevel);
                return $"2×2 타일을 선택한다. 선택한 타일에 10턴 동안 턴 종료 시 {wpDamage} 물리 데미지를 입힌다.";
            }
            if (definition is ScriptedSpellCardDefinition frostStorm && frostStorm.CardId == FrostStormRules.CardId &&
                frostStorm.EffectId == FrostStormRules.EffectId && !string.IsNullOrEmpty(baseText))
            {
                var summonLv = FrostStormRules.GetSummonedFrostLevel(frostStorm.EffectAmount, upgradeLevel);
                return summonLv > 0 ? $"{new string('★', summonLv)} 프로스트를 3마리 소환한다." : baseText;
            }
            if (definition is ScriptedSpellCardDefinition supereruption && supereruption.CardId == SupereruptionRules.CardId &&
                supereruption.EffectId == SupereruptionRules.EffectId && !string.IsNullOrEmpty(baseText))
            {
                var summonLv = SupereruptionRules.GetSummonedIgnisLevel(supereruption.EffectAmount, upgradeLevel);
                return summonLv > 0 ? $"{new string('★', summonLv)} 이그니스를 3마리 소환한다." : baseText;
            }
            if (definition is ScriptedSpellCardDefinition meteor && meteor.CardId == MeteorRules.CardId &&
                meteor.EffectId == MeteorRules.EffectId && !string.IsNullOrEmpty(baseText))
            {
                var meteorDamage = CardLevelSpellRules.ApplyDamageBonus(meteor.Damage, upgradeLevel);
                return baseText.Replace("마법 데미지 " + meteor.Damage, "마법 데미지 " + meteorDamage);
            }
            if (definition is ScriptedSpellCardDefinition earthquake && earthquake.CardId == EarthquakeRules.CardId &&
                earthquake.EffectId == EarthquakeRules.EffectId && !string.IsNullOrEmpty(baseText))
            {
                var earthquakeDamage = CardLevelSpellRules.ApplyDamageBonus(earthquake.Damage, upgradeLevel);
                return baseText.Replace("물리 데미지 " + earthquake.Damage, "물리 데미지 " + earthquakeDamage);
            }
            if (!(definition is ScriptedSpellCardDefinition spell) || spell.CardId != NuclearRules.CardId ||
                spell.EffectId != NuclearRules.EffectId || string.IsNullOrEmpty(baseText))
                return baseText;

            // Replace the immediate hit's complete phrase, preserving the separate +1 stack and 10/tick.
            var damage = CardLevelSpellRules.ApplyDamageBonus(spell.Damage, upgradeLevel);
            return baseText.Replace("고정 데미지 " + spell.Damage, "고정 데미지 " + damage);
        }
    }
}
