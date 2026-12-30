using System;
using System.Collections.Generic;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Localization;

namespace Project333.Runtime.Presentation.Battle
{
    /// <summary>Read-only tooltip projection. The battle is already filtered for the current viewer.</summary>
    public static class OccupantStatusTooltipCatalog
    {
        public static IReadOnlyList<OccupantSpecialEffectTooltip> BuildAttached(
            CardDefinition definition, OccupantState occupant, BattleState battleState)
            => BuildAttached(definition, occupant, battleState, null);

        public static IReadOnlyList<OccupantSpecialEffectTooltip> BuildAttached(
            CardDefinition definition, OccupantState occupant, BattleState battleState,
            Func<string, CardDefinition> cardDefinitionResolver)
        {
            if (occupant == null) throw new ArgumentNullException(nameof(occupant));
            var isEn = After333Localization.IsEnglish;
            var entries = new List<OccupantSpecialEffectTooltip>();
            AddStatBuffs(entries, occupant, isEn);
            if (occupant.HasEquippedWeapon)
            {
                var weaponName = ResolveWeaponName(occupant.EquippedWeaponCardId, cardDefinitionResolver, isEn);
                var extras = string.Empty;
                if (occupant.EquippedWeaponSciencePowerUpkeep > 0)
                {
                    extras += isEn
                        ? $", Power Upkeep: {occupant.EquippedWeaponSciencePowerUpkeep}"
                        : $", 전력 소모:{occupant.EquippedWeaponSciencePowerUpkeep}";
                }
                if (occupant.HasWeaponLifeSteal)
                {
                    extras += isEn ? ", Lifesteal" : ", 흡혈";
                }
                if (occupant.HasWeaponPurify)
                {
                    extras += isEn ? ", Purify" : ", 정화";
                }
                Add(entries,
                    isEn
                        ? $"Weapon ({weaponName}): ATK +{occupant.EquippedWeaponAttackBonus}, Durability {occupant.EquippedWeaponDurability}/{occupant.EquippedWeaponMaxDurability}{extras}"
                        : $"무기({weaponName}): 공격력 +{occupant.EquippedWeaponAttackBonus}, 내구도 {occupant.EquippedWeaponDurability}/{occupant.EquippedWeaponMaxDurability}{extras}",
                    OccupantTooltipKind.Buff);
            }
            if (occupant.NanoMachineHealAmount > 0)
                Add(entries,
                    isEn
                        ? $"Nano Machine: Restore +{occupant.NanoMachineHealAmount} HP at end of your turn"
                        : $"나노머신: 내 턴 종료 시 체력 +{occupant.NanoMachineHealAmount} 회복",
                    OccupantTooltipKind.Buff);
            if (occupant.IsInClosedDoorTraining)
                entries.Add(new OccupantSpecialEffectTooltip(
                    FormatTimedStatusTitle(
                        After333Localization.T("battle.status_closed_door_title", isEn ? "Closed-Door Training" : ClosedDoorTrainingRules.StatusTitle),
                        occupant.ClosedDoorTurnEndsRemaining),
                    After333Localization.Tf("battle.status_closed_door_desc", ClosedDoorTrainingRules.TurnStartQiGain),
                    OccupantTooltipKind.State));

            var berserkerBonus = occupant.BerserkerAttackBonus;
            if (berserkerBonus > 0)
                Add(entries, isEn ? $"Berserker: ATK +{berserkerBonus}" : $"버서커: 공격력 +{berserkerBonus}", OccupantTooltipKind.Buff);
            var packBonus = battleState == null ? 0
                : WerewolfRules.CalculatePackAttackBonus(occupant, battleState.GetBoard(occupant.OwnerId));
            if (packBonus > 0)
                Add(entries, isEn ? $"Werewolf: ATK +{packBonus}" : $"웨어울프: 공격력 +{packBonus}", OccupantTooltipKind.Buff);

            if (occupant.IsDrained)
                Add(entries,
                    isEn ? "Drained: Cannot act, effects/defense disabled, takes 3x damage" : "방전:모든 행동 불가 및 모든 효과·방어력 무효화, 받는 데미지 3배",
                    OccupantTooltipKind.Debuff);
            if (occupant.IsErasure)
                Add(entries, isEn ? "Silence" : "침묵", OccupantTooltipKind.Debuff);
            if (occupant.IsStunned)
                entries.Add(new OccupantSpecialEffectTooltip(
                    FormatTimedStatusTitle(
                        After333Localization.T("battle.status_stun_title", isEn ? "Stun" : "스턴"),
                        occupant.StunTurnEndsRemaining),
                    After333Localization.T("battle.status_stun_desc", isEn ? "Cannot attack, counterattack, move, or use Active" : "공격·반격·이동·액티브 불가"),
                    OccupantTooltipKind.Debuff));
            if (occupant.IsFrozen)
                entries.Add(new OccupantSpecialEffectTooltip(
                    FormatTimedStatusTitle(
                        After333Localization.T("battle.status_freeze_title", isEn ? "Frozen" : "빙결"),
                        occupant.FreezeTurnEndsRemaining),
                    After333Localization.T("battle.status_freeze_desc", isEn ? "Cannot attack, counterattack, use Active, move, or block" : "공격·반격·액티브 발동·이동·전열 차단 불가"),
                    OccupantTooltipKind.Debuff));
            if (occupant.IsUnderHuanShu)
                Add(entries, isEn ? "Huan Shu: Normal attacks hit a random target." : "환술:공격 시 무작위 대상을 공격한다.", OccupantTooltipKind.Debuff);
            if (occupant.IsFalloutTarget && occupant.FalloutStacks > 0)
                Add(entries, isEn ? "Fallout: Takes 10 fixed damage at the start of both players' turns." : "낙진: 양쪽 턴 시작마다 10의 고정 피해를 입는다.", OccupantTooltipKind.Debuff);

            AddDelayedDestruction(entries, occupant, battleState, isEn);
            if (occupant.IsDemonKingRevivalPending)
                Add(entries, isEn ? "Demon King Revival Pending" : "마왕 부활 대기", OccupantTooltipKind.State);
            else if (occupant.IsSealbound)
                entries.Add(new OccupantSpecialEffectTooltip(
                    FormatTimedStatusTitle(
                        After333Localization.T("battle.status_seal_title", isEn ? "Sealed" : "봉인"),
                        occupant.SealboundOwnerTurnStartsRemaining),
                    After333Localization.T("battle.status_seal_desc", isEn ? "While sealed, cannot act, be targeted, trigger effects, or take damage." : "봉인 중 행동·대상 지정·효과 발동이 불가능하고 피해를 받지 않는다."),
                    OccupantTooltipKind.State));
            // Current Hiding state (not merely the trait): cleared once revealed by attacking or damage.
            if (occupant.IsHiding)
                Add(entries, isEn ? "Stealth" : "은신", OccupantTooltipKind.Buff);
            if (occupant.HasGrantedFlying)
                Add(entries, isEn ? "Flying" : "비행", OccupantTooltipKind.Buff);
            if (occupant.InvincibleEffects.Count > 0)
                Add(entries, isEn ? "Invincible" : "무적", OccupantTooltipKind.Buff);
            AddArmedTraps(entries, occupant, battleState, cardDefinitionResolver, isEn);
            return entries;
        }

        public static IReadOnlyList<OccupantSpecialEffectTooltip> BuildInfluences(
            CardDefinition definition, OccupantState occupant, BattleState battleState)
        {
            if (occupant == null) throw new ArgumentNullException(nameof(occupant));
            var isEn = After333Localization.IsEnglish;
            var entries = new List<OccupantSpecialEffectTooltip>();
            if (battleState == null) return entries;

            var board = battleState.GetBoard(occupant.OwnerId);
            var auraPower = 0;
            foreach (var ally in board.EnumerateOccupants()) auraPower += ally.EffectiveSpellPower;
            if (auraPower > 0)
                Add(entries, isEn ? $"Spell Power +{auraPower}" : $"주문력 +{auraPower}", OccupantTooltipKind.Influence);

            var amplificationCount = 0;
            var manaPotionBonus = 0;
            // Same area source shares one compact label; identical damage packets retain their count.
            var areas = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var effect in battleState.PersistentEffects)
            {
                if (effect == null || effect.IsExpired) continue;
                if (effect.EffectId == MagicAmplificationCircleRules.EffectId && effect.OwnerId == occupant.OwnerId)
                {
                    amplificationCount++;
                    continue;
                }
                if (effect.EffectId == ManaPotionRules.EffectId && effect.OwnerId == occupant.OwnerId)
                {
                    manaPotionBonus += effect.SpellPowerBonus;
                    continue;
                }
                if (effect.RemainingTriggers <= 0) continue;
                if (effect.EffectId == "firewall")
                {
                    var targetOwner = effect.TargetsOwnerBoard ? effect.OwnerId : battleState.GetOpponent(effect.OwnerId).Id;
                    if (targetOwner == occupant.OwnerId && effect.TargetRow == occupant.Position.Row)
                        Group(areas, isEn ? "Firewall" : "파이어월", AreaValue(battleState, effect, isEn));
                }
                else if (effect.EffectId == BiochemicalBombRules.EffectId &&
                         effect.OwnerId != occupant.OwnerId &&
                         (effect.TargetStartColumn == BiochemicalBombRules.LeftAreaStartColumn ||
                          effect.TargetStartColumn == BiochemicalBombRules.RightAreaStartColumn) &&
                         occupant.Position.Column >= effect.TargetStartColumn &&
                         occupant.Position.Column < effect.TargetStartColumn + BiochemicalBombRules.AreaWidth)
                    Group(areas, isEn ? "Biochemical Bomb" : "생화학폭탄", AreaValue(battleState, effect, isEn));
                else if (effect.EffectId == WhitePhosphorusGrenadeRules.EffectId)
                {
                    var targetOwner = effect.TargetsOwnerBoard ? effect.OwnerId : battleState.GetOpponent(effect.OwnerId).Id;
                    if (targetOwner == occupant.OwnerId &&
                        effect.TargetStartColumn >= 0 &&
                        effect.TargetStartColumn <= WhitePhosphorusGrenadeRules.MaxStartColumn &&
                        WhitePhosphorusGrenadeRules.ContainsColumn(effect.TargetStartColumn, occupant.Position.Column))
                        Group(areas, isEn ? "White Phosphorus Grenade" : "백린 수류탄", AreaValue(battleState, effect, isEn));
                }
                else if (effect.EffectId == TimedBombRules.EffectId && effect.OwnerId != occupant.OwnerId)
                    Group(areas, isEn ? "Timed Bomb" : "시한폭탄", AreaValue(battleState, effect, isEn));
            }
            if (amplificationCount > 0)
                Add(entries,
                    isEn
                        ? $"Magic Amplification Circle: Spell Power +{amplificationCount * MagicAmplificationCircleRules.SpellPowerBonus}"
                        : $"마법 증폭진: 주문력 +{amplificationCount * MagicAmplificationCircleRules.SpellPowerBonus}",
                    OccupantTooltipKind.Influence);
            if (manaPotionBonus > 0)
                Add(entries,
                    isEn ? $"Mana Potion: Spell Power +{manaPotionBonus}" : $"마나포션: 주문력 +{manaPotionBonus}",
                    OccupantTooltipKind.Influence);
            foreach (var group in areas)
                Add(entries, group.Key + ": " + string.Join(", ", CombineIdenticalLines(group.Value)),
                    OccupantTooltipKind.Influence);
            return entries;
        }

        // Hand cards have no tile: only player-wide influences can apply here.
        public static IReadOnlyList<OccupantSpecialEffectTooltip> BuildHandInfluences(BattleState battle, PlayerId owner)
        {
            var isEn = After333Localization.IsEnglish;
            var entries = new List<OccupantSpecialEffectTooltip>();
            if (battle == null) return entries;
            var auraPower = 0;
            foreach (var ally in battle.GetBoard(owner).EnumerateOccupants()) auraPower += ally.EffectiveSpellPower;
            if (auraPower > 0) Add(entries, isEn ? $"Spell Power +{auraPower}" : $"주문력 +{auraPower}", OccupantTooltipKind.Influence);
            var amplification = 0;
            foreach (var effect in battle.PersistentEffects)
                if (effect != null && !effect.IsExpired && effect.OwnerId == owner &&
                    effect.EffectId == MagicAmplificationCircleRules.EffectId)
                    amplification += MagicAmplificationCircleRules.SpellPowerBonus;
            if (amplification > 0)
                Add(entries,
                    isEn ? $"Magic Amplification Circle: Spell Power +{amplification}" : $"마법 증폭진: 주문력 +{amplification}",
                    OccupantTooltipKind.Influence);
            var potion = 0;
            foreach (var effect in battle.PersistentEffects)
                if (effect != null && !effect.IsExpired && effect.OwnerId == owner &&
                    effect.EffectId == ManaPotionRules.EffectId)
                    potion += effect.SpellPowerBonus;
            if (potion > 0)
                Add(entries,
                    isEn ? $"Mana Potion: Spell Power +{potion}" : $"마나포션: 주문력 +{potion}",
                    OccupantTooltipKind.Influence);
            return entries;
        }

        private static void AddStatBuffs(List<OccupantSpecialEffectTooltip> entries, OccupantState occupant, bool isEn)
        {
            var trackedAttack = 0;
            var trackedHp = 0;
            var trackedPhysical = 0;
            var trackedMagic = 0;
            var sourceOrder = new List<string>();
            var totals = new Dictionary<string, int[]>(StringComparer.Ordinal);
            var auraSources = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (var buff in occupant.CombatStatBuffs)
            {
                trackedAttack += buff.AttackBonus;
                trackedHp += buff.MaxHpBonus;
                trackedPhysical += buff.PhysicalDefenseBonus;
                trackedMagic += buff.MagicDefenseBonus;
                if (!totals.TryGetValue(buff.SourceCardId, out var values))
                {
                    values = new int[4];
                    totals.Add(buff.SourceCardId, values);
                    sourceOrder.Add(buff.SourceCardId);
                }
                values[0] += buff.AttackBonus;
                values[1] += buff.MaxHpBonus;
                values[2] += buff.PhysicalDefenseBonus;
                values[3] += buff.MagicDefenseBonus;
                if ((buff.SourceCardId == "OrcChieftain" ||
                     buff.SourceCardId == OrcWarchiefRules.CardId ||
                     buff.SourceCardId == OrcShamanRules.CardId ||
                     buff.SourceCardId == "Sangun" ||
                     buff.SourceCardId == "MurimGrandStrategist") &&
                    !string.IsNullOrWhiteSpace(buff.SourceRuntimeId))
                {
                    if (!auraSources.TryGetValue(buff.SourceCardId, out var set))
                    {
                        set = new HashSet<string>(StringComparer.Ordinal);
                        auraSources.Add(buff.SourceCardId, set);
                    }
                    set.Add(buff.SourceRuntimeId);
                }
            }
            foreach (var source in sourceOrder)
            {
                var values = totals[source];
                var text = StatDescription(values[0], values[1], values[2], values[3], isEn);
                if (text.Length == 0) continue;
                var name = SourceName(source, isEn);
                if (auraSources.TryGetValue(source, out var set) && set.Count > 1)
                    name += " ×" + set.Count;
                Add(entries, name + ": " + text, OccupantTooltipKind.Buff);
            }
            var fallback = StatDescription(
                occupant.BaseAttack - occupant.OriginalAttack - trackedAttack,
                occupant.MaxHp - occupant.OriginalMaxHp - trackedHp,
                occupant.PhysicalDefense - occupant.OriginalPhysicalDefense - trackedPhysical,
                occupant.MagicDefense - occupant.OriginalMagicDefense - trackedMagic,
                isEn);
            if (fallback.Length > 0)
                Add(entries, (isEn ? "Stat Change: " : "능력치 변화: ") + fallback, OccupantTooltipKind.State);
        }
        private static string StatDescription(int attack, int maxHp, int physical, int magic, bool isEn)
        {
            var values = new List<string>();
            if (attack != 0) values.Add((isEn ? "ATK " : "공격력 ") + Signed(attack));
            if (maxHp != 0) values.Add((isEn ? "HP " : "체력 ") + Signed(maxHp));
            if (physical != 0) values.Add((isEn ? "Physical Def " : "물리 방어력 ") + Signed(physical));
            if (magic != 0) values.Add((isEn ? "Magic Def " : "마법 방어력 ") + Signed(magic));
            return string.Join(", ", values);
        }

        private static string Signed(int value) => value > 0 ? "+" + value : value.ToString();

        private static string SourceName(string sourceCardId, bool isEn)
        {
            if (string.IsNullOrWhiteSpace(sourceCardId))
                return isEn ? "Stat Change" : "능력치 변화";
            if (isEn)
            {
                if (sourceCardId == "DemonKing") return "Demon King Revival";
                return After333Localization.ResolveUiCardName(sourceCardId, sourceCardId);
            }

            return sourceCardId switch
            {
                "Hero" => "용사",
                "Daehwandan" => "대환단",
                PrimordialQiRules.CardId => PrimordialQiRules.DisplayName,
                "BioEnhancer" => "생체 강화제",
                "LifeInjector" => "라이프 인젝터",
                "PlasmaShield" => "플라즈마 쉴드",
                "ManaShield" => "마나쉴드",
                "DemonKing" => "마왕 부활",
                "OrcChieftain" => "오크 족장",
                // 2026-11-30: these auras showed their raw CardId in the long-press tooltip.
                OrcWarchiefRules.CardId => OrcWarchiefRules.DisplayName,
                OrcShamanRules.CardId => OrcShamanRules.DisplayName,
                "Sangun" => "영물:산군",
                "MurimGrandStrategist" => "무림맹 총군사",
                _ => After333Localization.ResolveUiCardName(sourceCardId, null),
            };
        }

        private static void AddDelayedDestruction(List<OccupantSpecialEffectTooltip> entries, OccupantState occupant, BattleState battle, bool isEn)
        {
            if (battle == null) return;
            foreach (var effect in battle.PersistentEffects)
            {
                if (effect == null || effect.IsExpired || effect.EffectId != "cheonra_jimang" ||
                    effect.TargetRuntimeId != occupant.RuntimeId) continue;
                Add(entries, isEn ? "Cheonra Jimang" : "천라지망", OccupantTooltipKind.Debuff);
                return;
            }
        }

        private static void AddArmedTraps(List<OccupantSpecialEffectTooltip> entries, OccupantState occupant,
            BattleState battle, Func<string, CardDefinition> cardDefinitionResolver, bool isEn)
        {
            if (battle == null || occupant.Kind != OccupantKind.Master || occupant.OwnerId != PlayerId.Player)
                return;
            foreach (var trap in battle.ArmedTraps)
            {
                if (trap == null || trap.OwnerId != PlayerId.Player) continue;
                var trapDefinition = cardDefinitionResolver?.Invoke(trap.CardId);
                var trapName = ResolveTrapDisplayName(trap.CardId, trapDefinition, isEn);
                var title = isEn ? $"Armed: {trapName}" : $"발동 대기: {trapName}";
                var description = ResolveTrapDescription(trap, isEn);
                entries.Add(new OccupantSpecialEffectTooltip(title, description, OccupantTooltipKind.State));
            }
        }

        private static string ResolveTrapDisplayName(string cardId, CardDefinition trapDefinition, bool isEn)
        {
            if (isEn)
            {
                if (string.IsNullOrWhiteSpace(cardId)) return "Trap";
                return After333Localization.ResolveUiCardName(cardId, trapDefinition?.DisplayName ?? cardId);
            }

            if (trapDefinition != null && !string.IsNullOrWhiteSpace(trapDefinition.DisplayName))
                return trapDefinition.DisplayName;
            return cardId switch
            {
                TrapReturnCardRules.CardId => TrapReturnCardRules.DisplayName,
                TrapMirrorFieldCardRules.CardId => TrapMirrorFieldCardRules.DisplayName,
                ReboundingQiCardRules.CardId => ReboundingQiCardRules.DisplayName,
                IllusionArrayCardRules.CardId => IllusionArrayCardRules.DisplayName,
                ExplosiveReactiveArmourCardRules.CardId => ExplosiveReactiveArmourCardRules.DisplayName,
                IronDomeCardRules.CardId => IronDomeCardRules.DisplayName,
                SummonTrapCardRules.CardId => SummonTrapCardRules.DisplayName,
                _ => string.IsNullOrWhiteSpace(cardId) ? "트랩" : After333Localization.ResolveUiCardName(cardId, null),
            };
        }

        private static string ResolveTrapDescription(ArmedTrapState trap, bool isEn)
        {
            var cost = FormatActivationCost(trap.ActivationCost, isEn);
            var trigger = FormatTrapTrigger(trap.TriggerType, isEn);
            var effect = FormatTrapEffect(trap, isEn);
            var detail = !string.IsNullOrEmpty(trigger) && !string.IsNullOrEmpty(effect)
                ? $"{trigger}, {effect}"
                : (!string.IsNullOrEmpty(trigger) ? trigger : effect);
            var prefix = isEn ? $"Activation Cost: {cost}" : $"발동 비용: {cost}";
            return string.IsNullOrEmpty(detail) ? prefix : $"{prefix} · {detail}";
        }

        private static string FormatActivationCost(ResourceSet cost, bool isEn)
        {
            var items = new List<string>(4);
            if (cost.Mana > 0) items.Add(isEn ? $"Mana {cost.Mana}" : $"마나 {cost.Mana}");
            if (cost.Qi > 0) items.Add(isEn ? $"Qi {cost.Qi}" : $"기 {cost.Qi}");
            if (cost.Power > 0) items.Add(isEn ? $"Power {cost.Power}" : $"전력 {cost.Power}");
            if (cost.Gold > 0) items.Add(isEn ? $"Gold {cost.Gold}" : $"골드 {cost.Gold}");
            return items.Count > 0 ? string.Join(", ", items) : (isEn ? "Free" : "무료");
        }

        private static string FormatTrapTrigger(TrapTriggerType triggerType, bool isEn)
        {
            if (isEn)
            {
                return triggerType switch
                {
                    TrapTriggerType.EnemyUnitAttacksMaster => "When an enemy unit attacks your Master",
                    TrapTriggerType.EnemyUnitAttacksUnit => "When an enemy unit attacks your unit",
                    TrapTriggerType.EnemyUnitAttacksOccupant => "When an enemy unit attacks your summon",
                    TrapTriggerType.EnemyMeleeUnitAttacksMaster => "When an enemy unit melee attacks your Master",
                    TrapTriggerType.EnemyRangedUnitAttacksMaster => "When an enemy ranged unit attacks your Master",
                    TrapTriggerType.EnemyUnitSummoned => "When the enemy summons a unit",
                    _ => string.Empty,
                };
            }

            return triggerType switch
            {
                TrapTriggerType.EnemyUnitAttacksMaster => "상대방 유닛이 내 마스터 공격 시",
                TrapTriggerType.EnemyUnitAttacksUnit => "상대방 유닛이 내 유닛 공격 시",
                TrapTriggerType.EnemyUnitAttacksOccupant => "상대방 유닛이 내 소환물 공격 시",
                TrapTriggerType.EnemyMeleeUnitAttacksMaster => "상대방 유닛이 내 마스터 근접 공격 시",
                TrapTriggerType.EnemyRangedUnitAttacksMaster => "상대방 원거리 유닛이 내 마스터 공격 시",
                TrapTriggerType.EnemyUnitSummoned => "상대방이 유닛 소환 시",
                _ => string.Empty,
            };
        }

        private static string FormatTrapEffect(ArmedTrapState trap, bool isEn)
        {
            if (isEn)
            {
                return trap.EffectType switch
                {
                    TrapEffectType.ReturnAttackerToHand => "cancel the attack and return it to hand",
                    TrapEffectType.ReflectAttackerAttackAsMagic => "cancel the attack and reflect its ATK as magic damage",
                    TrapEffectType.DestroyAttacker => "cancel the attack and destroy it",
                    TrapEffectType.CancelAttackAndDamageAttackerPhysical => trap.EffectAmount > 0
                        ? $"cancel the attack and deal {trap.EffectAmount} physical damage to it"
                        : "cancel the attack and deal physical damage to it",
                    TrapEffectType.DamageSummonedUnitPhysical => trap.EffectAmount > 0
                        ? $"deal {trap.EffectAmount} physical damage"
                        : "deal physical damage",
                    TrapEffectType.RedirectAttackToRandomEnemyOccupant => "cancel the attack and redirect it to a random enemy summon",
                    _ => string.Empty,
                };
            }

            return trap.EffectType switch
            {
                TrapEffectType.ReturnAttackerToHand => "공격 취소 후 그 유닛을 패로 복귀",
                TrapEffectType.ReflectAttackerAttackAsMagic => "공격 취소 후 공격력만큼 마법 피해 반사",
                TrapEffectType.DestroyAttacker => "공격 취소 후 그 유닛 파괴",
                TrapEffectType.CancelAttackAndDamageAttackerPhysical => trap.EffectAmount > 0
                    ? $"공격 취소 후 그 유닛에게 물리 피해 {trap.EffectAmount}"
                    : "공격 취소 후 그 유닛에게 물리 피해",
                TrapEffectType.DamageSummonedUnitPhysical => trap.EffectAmount > 0
                    ? $"물리 피해 {trap.EffectAmount}"
                    : "물리 피해",
                TrapEffectType.RedirectAttackToRandomEnemyOccupant => "공격 취소 후 무작위 상대 소환물을 공격",
                _ => string.Empty,
            };
        }

        private static string AreaValue(BattleState battle, PersistentEffectState effect, bool isEn)
        {
            var damage = SpellPowerRules.ApplyCurrent(battle, effect.OwnerId, effect.EffectDamage, effect.EffectDamageType);
            if (isEn)
            {
                var damageTypeEn = effect.EffectDamageType switch
                {
                    DamageType.Magic => "Magic",
                    DamageType.Fixed => "Fixed",
                    DamageType.Physical => "Physical",
                    _ => string.Empty,
                };
                return $"{damageTypeEn} Damage {damage}";
            }

            var damageType = effect.EffectDamageType switch
            {
                DamageType.Magic => "마법",
                DamageType.Fixed => "고정",
                DamageType.Physical => "물리",
                _ => string.Empty,
            };
            return $"{damageType} 피해 {damage}";
        }

        private static void Group(Dictionary<string, List<string>> groups, string title, string line)
        {
            if (!groups.TryGetValue(title, out var lines))
                groups.Add(title, lines = new List<string>());
            lines.Add(line);
        }

        private static List<string> CombineIdenticalLines(List<string> lines)
        {
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var line in lines) counts[line] = counts.TryGetValue(line, out var count) ? count + 1 : 1;
            var result = new List<string>();
            foreach (var pair in counts) result.Add(pair.Key + (pair.Value > 1 ? $" ×{pair.Value}" : string.Empty));
            return result;
        }

        private static string ResolveWeaponName(
            string cardId,
            Func<string, CardDefinition> cardDefinitionResolver,
            bool isEn)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                return isEn ? "Weapon" : "무기";
            }

            string koreanFallback = null;
            if (cardDefinitionResolver != null)
            {
                var def = cardDefinitionResolver(cardId);
                if (def != null && !string.IsNullOrWhiteSpace(def.DisplayName))
                {
                    koreanFallback = def.DisplayName;
                }
            }

            return After333Localization.ResolveUiCardName(cardId, koreanFallback);
        }

        private static string FormatTimedStatusTitle(string statusName, int remainingTurns)
        {
            if (remainingTurns <= 0)
            {
                return statusName;
            }

            var key = remainingTurns == 1
                ? "battle.status_with_turns_left_singular"
                : "battle.status_with_turns_left";
            return After333Localization.Tf(key, statusName, remainingTurns);
        }

        private static void Add(List<OccupantSpecialEffectTooltip> entries, string title, OccupantTooltipKind kind)
            => entries.Add(new OccupantSpecialEffectTooltip(title, string.Empty, kind));
    }
}
