using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Localization;

namespace Project333.Runtime.Presentation.Battle
{
    public enum OccupantTooltipKind
    {
        Ability,
        Buff,
        Debuff,
        State,
        Influence,
    }

    public sealed class OccupantSpecialEffectTooltip
    {
        public OccupantSpecialEffectTooltip(string title, string description, OccupantTooltipKind kind = OccupantTooltipKind.Ability)
        {
            Title = title ?? string.Empty;
            Description = description ?? string.Empty;
            Kind = kind;
        }

        public OccupantTooltipKind Kind { get; }

        public string Title { get; }

        public string Description { get; }
    }

    public static class OccupantSpecialEffectTooltipCatalog
    {
        public const string SpellPowerTooltipDescription = "마법 데미지를 입힐 때, 주문력만큼 증폭된 마법 데미지를 입힙니다.";
        public const string SpellPowerTooltipDescriptionEn = "When dealing magic damage, deals bonus magic damage equal to your Spell Power.";

        private static bool IsEn => After333Localization.IsEnglish;

        private static string FormatMultiHitTitle(int hits, bool isEn)
        {
            if (!isEn) return $"{hits}연타";
            switch (hits)
            {
                case 2: return "Double Strike";
                case 3: return "Triple Strike";
                case 4: return "Quad Strike";
                default: return $"{hits}-Hit";
            }
        }

        public static IReadOnlyList<OccupantSpecialEffectTooltip> Build(
            CardDefinition definition,
            OccupantState occupant)
        {
            if (occupant == null)
            {
                throw new ArgumentNullException(nameof(occupant));
            }

            var isEn = IsEn;
            var entries = new List<OccupantSpecialEffectTooltip>();
            if (Project333.Runtime.Application.Services.ActiveEffectService.HasActiveEffect(occupant))
                Add(entries,
                    isEn ? "Active" : "액티브",
                    isEn ? "Press the summon's Active button to trigger its active effect." : "소환물의 액티브 버튼을 눌러 액티브 효과를 발동시킬 수 있다.");
            if (occupant.HasDeploy)
                Add(entries,
                    isEn ? DeployRules.TooltipTitleEn : DeployRules.TooltipTitleKo,
                    isEn ? DeployRules.TooltipDescriptionEn : DeployRules.TooltipDescriptionKo);
            if (occupant.HasLegacy)
                Add(entries,
                    isEn ? "Legacy" : "유산",
                    isEn ? "Triggers an effect when this unit dies or is destroyed." : LegacyRules.TooltipDescription);
            if (occupant.HasRevive && !occupant.ReviveUsed)
                Add(entries,
                    isEn ? "Revive" : "소생",
                    isEn ? "Once per battle, revives with 1 HP when killed or destroyed. Buffs and status effects reset, and it cannot attack that turn." : ReviveRules.TooltipDescription);
            // 랜덤 머신 (2026-12-09): its random mana/qi/power gain is scripted (no TurnStartResourceGain),
            // but it is still a 생산 card, so it shows the shared 생산 tooltip too.
            if ((occupant.Kind == OccupantKind.Unit || occupant.Kind == OccupantKind.Building) &&
                (ProductionRules.HasProduction(occupant.TurnStartResourceGain) ||
                 (occupant.Kind == OccupantKind.Building &&
                  string.Equals(occupant.CardId, RandomMachineRules.CardId, StringComparison.Ordinal))))
                Add(entries,
                    isEn ? "Produce" : ProductionRules.Title,
                    isEn ? "Gains resources at the start of your turn." : ProductionRules.TooltipDescription);
            var powerUpkeep = GetPowerUpkeep(occupant);
            if (powerUpkeep > 0)
            {
                Add(
                    entries,
                    isEn ? $"Power Upkeep: {powerUpkeep}" : $"전력소모: {powerUpkeep}",
                    isEn
                        ? $"At the start of your turn, pay {powerUpkeep} Power. If unpaid, this summon becomes Drained."
                        : $"내 턴 시작 시 {powerUpkeep}의 전력을 지불해야한다. 지불하지 못하면 '방전' 디버프가 부여된다.");
                // This describes a possible result of the innate rule, not a current status.
                Add(entries,
                    isEn ? "Drained" : "방전",
                    isEn
                        ? "Cannot attack, counterattack, use Active effects, move, or block the front row. Card effects and special abilities are disabled. Physical and Magic Def count as 0, and damage taken is tripled."
                        : "공격·반격·액티브 발동·이동·전열 차단이 불가능하고 카드 효과와 특수효과가 무효화된다. 물리·마법 방어력을 0으로 취급하며 받는 데미지가 3배가 된다.");
            }

            if (occupant.Kind == OccupantKind.Master && occupant.HasEquippedWeapon)
            {
                Add(entries,
                    isEn ? WeaponRules.KeywordEn : WeaponRules.KeywordKo,
                    isEn ? WeaponRules.TooltipDescriptionEn : WeaponRules.TooltipDescriptionKo);
                if (occupant.EquippedWeaponSciencePowerUpkeep > 0)
                {
                    var weaponUpkeep = occupant.EquippedWeaponSciencePowerUpkeep;
                    Add(
                        entries,
                        isEn ? $"Power Upkeep: {weaponUpkeep}" : $"전력소모: {weaponUpkeep}",
                        isEn
                            ? WeaponRules.FormatWeaponPowerUpkeepTooltipEn(weaponUpkeep)
                            : WeaponRules.FormatWeaponPowerUpkeepTooltipKo(weaponUpkeep));
                }
                if (occupant.HasWeaponPurify)
                {
                    AddPurifyWithSilence(entries);
                }
            }

            if (occupant.HasInnateBerserker)
            {
                Add(entries,
                    isEn ? "Berserker" : "버서커",
                    isEn ? "Gains +1 ATK for each 1 HP lost." : KillingStarRules.InnateBerserkerTooltip);
            }
            else if (occupant.HasGrantedBerserker)
            {
                Add(entries,
                    isEn ? "Berserker" : "버서커",
                    isEn
                        ? $"Gains +1 ATK for each 1 HP below its baseline HP ({occupant.GrantedBerserkerBaselineHp}) when Killing Star was cast."
                        : KillingStarRules.GrantedBerserkerTooltip(occupant.GrantedBerserkerBaselineHp));
            }

            if (occupant.HitsPerAttack > 1)
            {
                Add(
                    entries,
                    FormatMultiHitTitle(occupant.HitsPerAttack, isEn),
                    isEn
                        ? $"Deals damage {occupant.HitsPerAttack} times when attacking or counterattacking."
                        : $"공격·반격 시 {occupant.HitsPerAttack}번 데미지를 가한다.");
            }

            if (occupant.HasPiercing)
            {
                Add(
                    entries,
                    isEn ? "Piercing" : "관통",
                    isEn
                        ? "Normal attacks also deal damage to the summon behind the target."
                        : "일반 공격 시 대상 뒤의 소환물에게도 피해를 입힌다.");
            }

            if (occupant.MaxAttacksPerTurn > 1)
            {
                var additionalAttacks = occupant.MaxAttacksPerTurn - 1;
                Add(
                    entries,
                    isEn ? $"Extra Attack {additionalAttacks}" : $"추가 공격 {additionalAttacks}",
                    isEn
                        ? $"Can attack {occupant.MaxAttacksPerTurn} times per turn."
                        : $"한 턴에 {occupant.MaxAttacksPerTurn}회 공격할 수 있다.");
            }

            if (occupant.HasEndure)
            {
                Add(
                    entries,
                    isEn ? "Indomitable" : "불굴",
                    isEn
                        ? "Survives the first lethal blow with 1 HP remaining."
                        : "처음 받는 치명적인 피해를 버티고 HP 1로 생존한다.");
            }

            if (occupant.HasShielder)
            {
                Add(
                    entries,
                    isEn ? "Shielder" : "쉴더",
                    isEn
                        ? "Intercepts normal attacks and single-target spells aimed at the ally directly behind. Excess damage carries over to the original target."
                        : "바로 뒤의 아군이 받는 일반 공격과 단일 대상 스펠의 피해를 대신 받는다. 초과한 피해는 원래 대상이 받는다.");
            }

            if (occupant.HasLifeSteal || (occupant.Kind == OccupantKind.Master && occupant.HasWeaponLifeSteal))
            {
                Add(
                    entries,
                    isEn ? "Lifesteal" : "흡혈",
                    isEn
                        ? "Restores HP equal to the actual damage dealt to a unit during attacks or counterattacks."
                        : "공격·반격 계산 후 공격한 유닛에게 실제로 입힌 피해만큼 회복한다.");
            }

            if (occupant.HasPurify)
            {
                AddPurifyWithSilence(entries);
            }

            if (occupant.HasRush)
            {
                Add(entries,
                    isEn ? "Rush" : "속공",
                    isEn ? "Can attack immediately on the turn it is summoned." : "소환한 턴에 즉시 공격할 수 있다.");
            }

            if (definition != null && definition.HasReplicate)
            {
                Add(
                    entries,
                    isEn ? "Replicate" : "복제",
                    isEn
                        ? "After playing, adds a temporary copy of the original card to your hand. The copy disappears at the end of the turn."
                        : "사용 후 원래 카드의 임시 사본을 손패에 추가한다. 사본은 턴 종료 시 사라진다.");
            }

            if (DemonKingRules.IsDemonKing(occupant))
            {
                var revivalDescription = isEn
                    ? "Sealed on its tile upon death. Revives with +33 ATK/HP at the start of the 3rd turn of the player whose turn it died on."
                    : "사망 시 그 타일에서 봉인된다. 사망 당시 턴 플레이어의 다음 세 번째 턴 시작에 ATK/HP +33을 얻고 부활한다.";
                Add(entries, isEn ? "Demon King's Return" : "마왕의 귀환", revivalDescription);
            }

            var sealboundTurns = GetSealboundOwnerTurnStarts(definition);
            if (sealboundTurns > 0)
            {
                Add(
                    entries,
                    isEn ? $"Sealed {sealboundTurns}" : $"봉인 {sealboundTurns}",
                    isEn
                        ? $"Remains sealed until {sealboundTurns} of your turn starts have passed. While sealed, cannot act, be targeted, trigger effects, or take damage."
                        : $"내 턴 시작을 {sealboundTurns}번 맞을 때까지 봉인된다. 봉인 중 행동·대상 지정·효과 발동이 불가능하고 피해를 받지 않는다.");
            }

            if (occupant.HasHiding || AssassinRules.IsAssassin(occupant) || MasterAssassinRules.IsMasterAssassin(occupant))
            {
                AddHidingWithCritical(entries);
            }

            if (occupant.HasFlying)
            {
                Add(
                    entries,
                    isEn ? "Flying" : "비행",
                    isEn
                        ? "Takes half damage from non-Flying melee normal attacks. Ignores front-row protection and does not block the front row."
                        : "비행이 없는 근접 유닛의 일반 공격 데미지를 절반만 받는다. 전열 차단을 무시하며, 전열 차단을 하지 않는다.");
            }

            if (string.Equals(occupant.CardId, BlueDragonPresentationAssets.CardId, StringComparison.Ordinal) ||
                string.Equals(occupant.CardId, FrostRules.CardId, StringComparison.Ordinal))
            {
                Add(
                    entries,
                    isEn ? "Frozen" : "빙결",
                    isEn
                        ? "Cannot attack, counterattack, use Active effects, move, or block the front row."
                        : "일반 공격·반격·액티브 발동·이동·전열 차단 불가");
            }

            if (occupant.SpellPower > 0)
            {
                Add(
                    entries,
                    isEn ? $"Spell Power +{occupant.SpellPower}" : $"주문력 +{occupant.SpellPower}",
                    isEn ? SpellPowerTooltipDescriptionEn : SpellPowerTooltipDescription);
            }

            if (HasInnateInvincible(definition))
            {
                Add(entries,
                    isEn ? "Invincible" : "무적",
                    isEn ? "HP cannot be reduced by physical, magic, or fixed damage." : "물리·마법·고정 피해로 HP가 감소하지 않는다.");
            }

            return entries;
        }

        // Cards outside the battlefield have innate rules but no occupant status.
        public static IReadOnlyList<OccupantSpecialEffectTooltip> Build(CardDefinition definition)
        {
            if (definition is UnitCardDefinition unit)
                return Build(definition, new UnitState("preview", unit.CardId,
                    Project333.Runtime.Domain.Battle.PlayerId.Player, new Project333.Runtime.Domain.Board.TileCoord(0, 0),
                    unit.AttackType, unit.Attack, unit.Health, unit.CanMove, unit.IsScience, unit.SciencePowerUpkeep,
                    turnStartResourceGain: unit.TurnStartResourceGain, maxAttacksPerTurn: unit.MaxAttacksPerTurn, hitsPerAttack: unit.HitsPerAttack,
                    hasBerserker: unit.HasBerserker, hasEndure: unit.HasEndure, hasShielder: unit.HasShielder,
                    hasLifeSteal: unit.HasLifeSteal, hasRush: unit.HasRush, hasHiding: unit.HasHiding,
                    hasFlying: unit.HasFlying, spellPower: unit.SpellPower, hasPiercing: unit.HasPiercing,
                    hasPurify: unit.HasPurify));
            if (definition is BuildingCardDefinition building)
                return Build(definition, new BuildingState("preview", building.CardId,
                    Project333.Runtime.Domain.Battle.PlayerId.Player, new Project333.Runtime.Domain.Board.TileCoord(0, 0),
                    building.CanAttack, building.Attack, building.Health,
                    turnStartResourceGain: building.TurnStartResourceGain, sciencePowerUpkeep: building.SciencePowerUpkeep,
                    hasFlying: building.HasFlying, spellPower: building.SpellPower, hasPiercing: building.HasPiercing));
            var isEn = IsEn;
            var entries = new List<OccupantSpecialEffectTooltip>();
            if (definition is PersistentResourceSpellCardDefinition persistent &&
                ProductionRules.HasProduction(persistent.TurnStartResourceGain))
                Add(entries,
                    isEn ? "Produce" : ProductionRules.Title,
                    isEn ? "Gains resources at the start of your turn." : ProductionRules.TooltipDescription);
            if (definition is ScriptedSpellCardDefinition spell &&
                spell.CardId == NuclearRules.CardId && spell.EffectId == NuclearRules.EffectId)
                Add(entries,
                    isEn ? "Fallout" : "낙진",
                    isEn ? "Takes 10 fixed damage at the start of both players' turns." : "양쪽 턴 시작마다 10의 고정 피해를 받는다.");
            if (definition is ScriptedSpellCardDefinition acupointSeal &&
                acupointSeal.CardId == AcupointSealRules.CardId && acupointSeal.EffectId == AcupointSealRules.EffectId)
                Add(entries,
                    isEn ? "Stun" : "스턴",
                    isEn ? "Cannot attack, counterattack, move, or use Active effects." : "일반 공격·반격·이동·액티브 발동 불가");
            if (definition is ScriptedSpellCardDefinition jetpack &&
                jetpack.CardId == JetpackRules.CardId && jetpack.EffectId == JetpackRules.EffectId)
                Add(entries,
                    isEn ? "Flying" : "비행",
                    isEn ? "Takes half damage from non-Flying melee normal attacks. Ignores front-row protection and does not block the front row." : "비행이 없는 근접 유닛의 일반 공격 데미지를 절반만 받는다. 전열 차단을 무시하며, 전열 차단을 하지 않는다.");
            if (definition is ScriptedSpellCardDefinition tome &&
                tome.CardId == StarAbsorbingTomeRules.CardId && tome.EffectId == StarAbsorbingTomeRules.EffectId)
                Add(entries,
                    isEn ? "Lifesteal" : "흡혈",
                    isEn ? "Restores HP equal to the actual damage dealt to a unit during attacks or counterattacks." : "공격·반격 계산 후 공격한 유닛에게 실제로 입힌 피해만큼 회복한다.");
            if (definition is ScriptedSpellCardDefinition closedDoor &&
                closedDoor.CardId == ClosedDoorTrainingRules.CardId && closedDoor.EffectId == ClosedDoorTrainingRules.EffectId)
                Add(entries,
                    isEn ? "Produce" : ProductionRules.Title,
                    isEn ? "Gains resources at the start of your turn." : ProductionRules.TooltipDescription);
            if (definition is ScriptedSpellCardDefinition manaPotion &&
                manaPotion.CardId == ManaPotionRules.CardId && manaPotion.EffectId == ManaPotionRules.EffectId)
                Add(entries,
                    isEn ? "Spell Power" : "주문력",
                    isEn ? SpellPowerTooltipDescriptionEn : SpellPowerTooltipDescription);
            if (definition is ScriptedSpellCardDefinition killingStar &&
                killingStar.CardId == KillingStarRules.CardId && killingStar.EffectId == KillingStarRules.EffectId)
                Add(entries,
                    isEn ? "Berserker" : "버서커",
                    isEn ? "Gains +1 ATK for each 1 HP below the unit's HP when Killing Star was cast." : KillingStarRules.SpellCardBerserkerTooltip);
            if (definition is ScriptedSpellCardDefinition flashbang &&
                flashbang.CardId == FlashbangRules.CardId && flashbang.EffectId == FlashbangRules.EffectId)
            {
                AddHidingWithCritical(entries);
                Add(entries,
                    isEn ? "Stun" : "스턴",
                    isEn ? "Cannot attack, counterattack, move, or use Active effects." : "일반 공격·반격·이동·액티브 발동 불가");
            }
            if (definition is ScriptedSpellCardDefinition cryoGrenade &&
                cryoGrenade.CardId == CryoGrenadeRules.CardId && cryoGrenade.EffectId == CryoGrenadeRules.EffectId)
            {
                Add(entries,
                    isEn ? "Frozen" : "빙결",
                    isEn ? "Cannot attack, counterattack, use Active effects, move, or block the front row." : "일반 공격·반격·액티브 발동·이동·전열 차단 불가");
            }
            if (definition is ScriptedSpellCardDefinition emp &&
                emp.CardId == EmpRules.CardId && emp.EffectId == EmpRules.EffectId)
            {
                // EMP targets power-upkeep summons; the amount varies per summon, so no number here.
                Add(
                    entries,
                    isEn ? "Power Upkeep" : "전력소모",
                    isEn
                        ? "At the start of your turn, pay the listed Power. If unpaid, this summon becomes Drained."
                        : "내 턴 시작 시 표시된 만큼의 전력을 지불해야한다. 지불하지 못하면 '방전' 디버프가 부여된다.");
                Add(
                    entries,
                    isEn ? "Drained" : "방전",
                    isEn
                        ? "Cannot attack, counterattack, use Active effects, move, or block the front row. Card effects and special abilities are disabled. Physical and Magic Def count as 0, and damage taken is tripled."
                        : "공격·반격·액티브 발동·이동·전열 차단이 불가능하고 카드 효과와 특수효과가 무효화된다. 물리·마법 방어력을 0으로 취급하며 받는 데미지가 3배가 된다.");
            }
            if (definition != null && definition.HasReplicate)
                Add(entries,
                    isEn ? "Replicate" : "복제",
                    isEn ? "After playing, adds a temporary copy of the original card to your hand. The copy disappears at the end of the turn." : "사용 후 원래 카드의 임시 사본을 손패에 추가한다. 사본은 턴 종료 시 사라진다.");
            if (definition != null && definition.HasTrap)
                Add(entries,
                    isEn ? "Trap" : "트랩",
                    isEn
                        ? "Installed for free. When triggered, pays its activation cost and activates once. If you lack the cost, it stays armed. Hidden from the opponent until triggered. Only one copy of the same trap can be armed at a time."
                        : "무료로 설치한다. 조건 충족 시 발동 비용을 지불하고 한 번 발동한다. 비용이 부족하면 설치 상태를 유지한다. 발동 전에는 상대에게 종류가 공개되지 않는다. 같은 트랩은 동시에 하나만 설치할 수 있다.");
            if (definition != null && definition.HasWeapon)
            {
                Add(entries,
                    isEn ? WeaponRules.KeywordEn : WeaponRules.KeywordKo,
                    isEn ? WeaponRules.TooltipDescriptionEn : WeaponRules.TooltipDescriptionKo);
                if (definition is WeaponSpellCardDefinition weapon)
                {
                    if (weapon.SciencePowerUpkeep > 0)
                    {
                        Add(
                            entries,
                            isEn ? $"Power Upkeep: {weapon.SciencePowerUpkeep}" : $"전력소모: {weapon.SciencePowerUpkeep}",
                            isEn
                                ? WeaponRules.FormatWeaponPowerUpkeepTooltipEn(weapon.SciencePowerUpkeep)
                                : WeaponRules.FormatWeaponPowerUpkeepTooltipKo(weapon.SciencePowerUpkeep));
                    }
                    if (weapon.HasLifeSteal)
                    {
                        Add(
                            entries,
                            isEn ? "Lifesteal" : "흡혈",
                            isEn
                                ? "Restores HP equal to the actual damage dealt to a unit during attacks or counterattacks."
                                : "공격·반격 계산 후 공격한 유닛에게 실제로 입힌 피해만큼 회복한다.");
                    }
                    if (weapon.HasPurify)
                    {
                        AddPurifyWithSilence(entries);
                    }
                    if (DeployRules.HasDeploy(weapon.CardId))
                    {
                        Add(
                            entries,
                            isEn ? DeployRules.TooltipTitleEn : DeployRules.TooltipTitleKo,
                            isEn ? DeployRules.TooltipDescriptionEn : DeployRules.TooltipDescriptionKo);
                        if (DeployRules.GetEffectKind(weapon.CardId) == DeployEffectKind.TargetedUnitGrantRevive)
                        {
                            Add(
                                entries,
                                isEn ? "Revive" : "소생",
                                isEn
                                    ? "Once per battle, revives with 1 HP when killed or destroyed. Buffs and status effects reset, and it cannot attack that turn."
                                    : ReviveRules.TooltipDescription);
                        }
                    }
                }
            }
            return entries;
        }


        public const string HidingTooltipDescription =
            "상대의 일반 공격과 단일 대상 마법의 대상이 되지 않으며 전열을 막지 않는다. 은신 상태에서 일반 공격 시 해당 공격의 모든 타격이 치명타가 되고 은신이 해제된다. 피해를 받으면 은신이 해제된다.";
        public const string HidingTooltipDescriptionEn =
            "Cannot be targeted by enemy normal attacks or single-target spells, and does not block the front row. Making a normal attack from Stealth deals Critical damage on all hits and breaks Stealth. Taking damage also breaks Stealth.";
        public const string CriticalTooltipDescription =
            "방어력 등 피해 계산을 마친 최종 피해를 2배로 준다.";
        public const string CriticalTooltipDescriptionEn =
            "Doubles final damage after defense and other calculations.";

        // User rule 2026-11-22: wherever 은신 is shown, 치명타 is always shown right after it,
        // so every current and future Hiding card gets both tooltips from this single helper.
        private static void AddHidingWithCritical(List<OccupantSpecialEffectTooltip> entries)
        {
            var isEn = IsEn;
            Add(entries, isEn ? "Stealth" : "은신", isEn ? HidingTooltipDescriptionEn : HidingTooltipDescription);
            Add(entries, isEn ? "Critical" : "치명타", isEn ? CriticalTooltipDescriptionEn : CriticalTooltipDescription);
        }

        // User rule 2026-12-22: wherever 정화 (Purify) is shown, 침묵 (Silence) is always shown right after it,
        // and 침묵/Silences is bolded inside the Purify tooltip description.
        private static void AddPurifyWithSilence(List<OccupantSpecialEffectTooltip> entries)
        {
            var isEn = IsEn;
            Add(entries,
                isEn ? PurifyRules.KeywordEn : PurifyRules.KeywordKo,
                isEn ? PurifyRules.TooltipDescriptionEn : PurifyRules.TooltipDescriptionKo);
            Add(entries,
                isEn ? PurifyRules.SilenceTooltipTitleEn : PurifyRules.SilenceTooltipTitleKo,
                isEn ? PurifyRules.SilenceTooltipDescriptionEn : PurifyRules.SilenceTooltipDescriptionKo);
        }

        public static int GetLeftColumnCount(int totalCount)
        {
            if (totalCount <= 0)
            {
                return 0;
            }

            return totalCount <= 2
                ? totalCount
                : (totalCount + 1) / 2;
        }

        private static int GetPowerUpkeep(OccupantState occupant)
        {
            return occupant switch
            {
                UnitState unit => Math.Max(0, unit.SciencePowerUpkeep),
                BuildingState building => Math.Max(0, building.SciencePowerUpkeep),
                _ => 0,
            };
        }

        private static int GetSealboundOwnerTurnStarts(CardDefinition definition)
        {
            return definition switch
            {
                UnitCardDefinition unit => unit.SealboundOwnerTurnStarts,
                BuildingCardDefinition building => building.SealboundOwnerTurnStarts,
                _ => 0,
            };
        }

        private static bool HasInnateInvincible(CardDefinition definition)
        {
            return definition switch
            {
                UnitCardDefinition unit => unit.InvincibleDuration != InvincibleDurationType.None,
                BuildingCardDefinition building => building.InvincibleDuration != InvincibleDurationType.None,
                _ => false,
            };
        }

        private static void Add(
            ICollection<OccupantSpecialEffectTooltip> entries,
            string title,
            string description)
        {
            entries.Add(new OccupantSpecialEffectTooltip(title, description));
        }
    }
}
