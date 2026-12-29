using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Localization;

namespace Project333.Runtime.Presentation.OwnedCards
{
    public enum OwnedCardDetailKind
    {
        Unit,
        Building,
        Spell
    }

    public enum OwnedCardCostResource
    {
        Mana,
        Qi,
        Power,
        Gold
    }

    public enum OwnedCardUpgradeButtonState
    {
        Ready,
        NotEnoughCards,
        NotEnoughGold,
        MaxLevel,
        NotUpgradeable,
        // 2026-12-12 (CC-20261212-07): appended so earlier numeric values stay the same.
        NotEnoughStardust
    }

    public sealed class OwnedCardCostPart
    {
        public OwnedCardCostPart(OwnedCardCostResource resource, int amount)
        {
            Resource = resource;
            Amount = amount;
        }

        public OwnedCardCostResource Resource { get; }
        public int Amount { get; }
    }

    public enum OwnedCardStatIconKind
    {
        None,
        Attack,
        Health,
        PhysicalDefense,
        MagicDefense,
        AttackType,
        DamageType,
        Move,
        Durability
    }

    public sealed class OwnedCardStatCell
    {
        private OwnedCardStatCell(string label, string value, IReadOnlyList<OwnedCardCostPart> costParts,
            int baseValue = 0, int bonus = 0,
            OwnedCardStatIconKind iconKind = OwnedCardStatIconKind.None,
            AttackType attackTypeHint = AttackType.Melee,
            DamageType damageTypeHint = DamageType.None,
            bool canMoveHint = false)
        {
            Label = label;
            Value = value;
            CostParts = costParts;
            BaseValue = baseValue;
            Bonus = bonus;
            IconKind = iconKind;
            AttackTypeHint = attackTypeHint;
            DamageTypeHint = damageTypeHint;
            CanMoveHint = canMoveHint;
        }

        public string Label { get; }
        // Current value including the owned upgrade level (e.g. "72").
        public string Value { get; }
        // Non-empty only for cost cells; an empty cost list still renders Value ("0").
        public IReadOnlyList<OwnedCardCostPart> CostParts { get; }
        public bool IsCost => CostParts != null;
        // Unupgraded value and the upgrade gain, shown as "72(66+6)" when Bonus > 0 (user 2026-12-02).
        public int BaseValue { get; }
        public int Bonus { get; }
        public bool HasBonus => Bonus > 0;
        public OwnedCardStatIconKind IconKind { get; }
        public AttackType AttackTypeHint { get; }
        public DamageType DamageTypeHint { get; }
        public bool CanMoveHint { get; }

        public static OwnedCardStatCell Text(string label, string value,
            OwnedCardStatIconKind iconKind = OwnedCardStatIconKind.None,
            AttackType attackTypeHint = AttackType.Melee,
            DamageType damageTypeHint = DamageType.None,
            bool canMoveHint = false)
        {
            return new OwnedCardStatCell(label, value, null, 0, 0, iconKind, attackTypeHint, damageTypeHint, canMoveHint);
        }

        public static OwnedCardStatCell Leveled(string label, int baseValue, int currentValue,
            OwnedCardStatIconKind iconKind = OwnedCardStatIconKind.None,
            AttackType attackTypeHint = AttackType.Melee,
            DamageType damageTypeHint = DamageType.None)
        {
            return new OwnedCardStatCell(label, currentValue.ToString(CultureInfo.InvariantCulture), null,
                baseValue, currentValue - baseValue, iconKind, attackTypeHint, damageTypeHint);
        }

        public static OwnedCardStatCell Cost(string label, ResourceSet cost)
        {
            var parts = new List<OwnedCardCostPart>(2);
            if (cost != null)
            {
                if (cost.Mana > 0) parts.Add(new OwnedCardCostPart(OwnedCardCostResource.Mana, cost.Mana));
                if (cost.Qi > 0) parts.Add(new OwnedCardCostPart(OwnedCardCostResource.Qi, cost.Qi));
                if (cost.Power > 0) parts.Add(new OwnedCardCostPart(OwnedCardCostResource.Power, cost.Power));
                if (cost.Gold > 0) parts.Add(new OwnedCardCostPart(OwnedCardCostResource.Gold, cost.Gold));
            }

            return new OwnedCardStatCell(label, FormatCostText(parts), parts.AsReadOnly());
        }

        private static string FormatCostText(IReadOnlyList<OwnedCardCostPart> parts)
        {
            if (parts.Count == 0) return "0";
            var builder = new StringBuilder();
            for (var i = 0; i < parts.Count; i++)
            {
                if (i > 0) builder.Append(" + ");
                builder.Append(OwnedCardDetailModel.FormatResourceName(parts[i].Resource));
                builder.Append(' ');
                builder.Append(parts[i].Amount.ToString(CultureInfo.InvariantCulture));
            }

            return builder.ToString();
        }
    }

    /// <summary>
    /// Everything the landscape owned-card window shows (user 2026-12-02), independent of uGUI objects.
    /// Values come from the current battle definition; the server still authorizes every upgrade.
    /// </summary>
    public sealed class OwnedCardDetailModel
    {
        private OwnedCardDetailModel()
        {
        }

        public OwnedCardDetailKind Kind { get; private set; }
        public CardRarity Rarity { get; private set; }
        public string RarityLabel { get; private set; } = string.Empty;
        public string DisplayName { get; private set; } = string.Empty;
        // 유닛 / 건물 / 마법 (traps: 마법 · 트랩) chip in the window's top-right (user 2026-12-02).
        public string TypeLabel { get; private set; } = string.Empty;
        public string AffiliationLine { get; private set; } = string.Empty;
        public int UpgradeLevel { get; private set; }
        public string LevelText => "Lv." + UpgradeLevel.ToString(CultureInfo.InvariantCulture);
        public int CopyCount { get; private set; }
        public bool IsUpgradeable { get; private set; }
        public bool HasNextLevel { get; private set; }
        public int NextLevel { get; private set; }
        public int RequiredCopies { get; private set; }
        public long RequiredGold { get; private set; }
        public long RequiredStardust { get; private set; }
        public string CopyProgressText { get; private set; } = string.Empty;
        public bool ShowsCopyProgressBar { get; private set; }
        public float CopyProgress { get; private set; }
        public IReadOnlyList<OwnedCardStatCell> StatCells { get; private set; } = Array.Empty<OwnedCardStatCell>();
        public string EffectText { get; private set; } = string.Empty;
        public bool IsNoEffect { get; private set; }
        public OwnedCardUpgradeButtonState ButtonState { get; private set; } = OwnedCardUpgradeButtonState.NotUpgradeable;
        public string ButtonTitle { get; private set; } = string.Empty;
        public string ButtonIncreaseText { get; private set; } = string.Empty;
        public bool ButtonShowsGoldCost { get; private set; }

        public static OwnedCardDetailModel Unavailable(string displayName, string message)
        {
            return new OwnedCardDetailModel
            {
                Kind = OwnedCardDetailKind.Spell,
                DisplayName = displayName ?? string.Empty,
                EffectText = message ?? string.Empty,
                ButtonTitle = After333Localization.IsEnglish ? "Not Upgradeable" : "강화 불가"
            };
        }

        public static string HpStatLabel => After333Localization.IsEnglish ? "HP" : "체력";

        public static OwnedCardDetailModel Build(
            CardDefinition definition,
            string displayName,
            CardRarity rarity,
            CardAffiliation affiliation,
            string effectText,
            string specialEffectText,
            int copyCount,
            int upgradeLevel,
            long availableGold,
            long availableStardust = long.MaxValue)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));

            var isEn = After333Localization.IsEnglish;
            var level = Math.Max(0, upgradeLevel);
            var copies = Math.Max(0, copyCount);
            var fallbackDisplayName = string.IsNullOrWhiteSpace(displayName) ? null : displayName;
            var model = new OwnedCardDetailModel
            {
                Kind = definition is UnitCardDefinition ? OwnedCardDetailKind.Unit
                    : definition is BuildingCardDefinition ? OwnedCardDetailKind.Building
                    : OwnedCardDetailKind.Spell,
                Rarity = rarity,
                RarityLabel = FormatRarityLabel(rarity),
                DisplayName = After333Localization.ResolveUiCardName(definition.CardId, fallbackDisplayName),
                UpgradeLevel = level,
                CopyCount = copies,
                IsUpgradeable = CardUpgradeRules.IsCardUpgradeable(definition)
            };

            if (isEn)
            {
                model.TypeLabel = model.Kind == OwnedCardDetailKind.Unit ? "Unit"
                    : model.Kind == OwnedCardDetailKind.Building ? "Building"
                    : definition is TrapSpellCardDefinition ? "Spell · Trap"
                    : definition is WeaponSpellCardDefinition ? "Spell · Weapon" : "Spell";
            }
            else
            {
                model.TypeLabel = model.Kind == OwnedCardDetailKind.Unit ? "유닛"
                    : model.Kind == OwnedCardDetailKind.Building ? "건물"
                    : definition is TrapSpellCardDefinition ? "마법 · 트랩"
                    : definition is WeaponSpellCardDefinition ? "마법 · 무기" : "마법";
            }

            model.AffiliationLine = BuildAffiliationLine(definition, affiliation);
            model.StatCells = BuildStatCells(definition, level, model.IsUpgradeable).AsReadOnly();
            model.EffectText = BuildEffectText(definition, effectText, specialEffectText, level);
            model.IsNoEffect = string.IsNullOrWhiteSpace(model.EffectText) ||
                               string.Equals(model.EffectText, "효과 없음", StringComparison.Ordinal) ||
                               string.Equals(model.EffectText, "No Effect", StringComparison.Ordinal);
            ApplyUpgradeState(model, definition, availableGold, availableStardust);
            return model;
        }

        private static void ApplyUpgradeState(OwnedCardDetailModel model, CardDefinition definition, long availableGold,
            long availableStardust)
        {
            var isEn = After333Localization.IsEnglish;
            if (!model.IsUpgradeable)
            {
                model.CopyProgressText = isEn ? $"Owned {model.CopyCount}" : $"보유 카드 {model.CopyCount}장";
                model.ButtonState = OwnedCardUpgradeButtonState.NotUpgradeable;
                model.ButtonTitle = isEn ? "Not Upgradeable" : "강화 불가";
                return;
            }

            if (!EconomyConfigState.TryGetNextUpgradeCost(model.UpgradeLevel, out var cost))
            {
                model.CopyProgressText = isEn ? $"Owned {model.CopyCount} · MAX" : $"보유 카드 {model.CopyCount}장 · MAX";
                model.ShowsCopyProgressBar = true;
                model.CopyProgress = 1f;
                model.ButtonState = OwnedCardUpgradeButtonState.MaxLevel;
                model.ButtonTitle = "MAX";
                return;
            }

            model.HasNextLevel = true;
            model.NextLevel = cost.LevelTo;
            model.RequiredCopies = cost.RequiredCopyCount;
            model.RequiredGold = cost.RequiredResourceGold;
            model.RequiredStardust = cost.RequiredStardust;
            model.CopyProgressText = isEn
                ? $"Owned {model.CopyCount} / {cost.RequiredCopyCount}"
                : $"보유 카드 {model.CopyCount} / {cost.RequiredCopyCount}";
            model.ShowsCopyProgressBar = true;
            model.CopyProgress = cost.RequiredCopyCount <= 0
                ? 1f
                : Math.Min(1f, model.CopyCount / (float)cost.RequiredCopyCount);
            model.ButtonIncreaseText = BuildIncreaseText(definition, cost.LevelTo);
            model.ButtonShowsGoldCost = true;
            if (model.CopyCount < cost.RequiredCopyCount)
            {
                model.ButtonState = OwnedCardUpgradeButtonState.NotEnoughCards;
                model.ButtonTitle = isEn ? "Need Cards" : "카드 부족";
            }
            else if (availableGold < cost.RequiredResourceGold)
            {
                model.ButtonState = OwnedCardUpgradeButtonState.NotEnoughGold;
                model.ButtonTitle = isEn ? "Need Gold" : "골드 부족";
            }
            else if (availableStardust < cost.RequiredStardust)
            {
                model.ButtonState = OwnedCardUpgradeButtonState.NotEnoughStardust;
                model.ButtonTitle = isEn ? "Need Stardust" : "별의 조각 부족";
            }
            else
            {
                model.ButtonState = OwnedCardUpgradeButtonState.Ready;
                model.ButtonTitle = "Level Up";
            }
        }

        private static List<OwnedCardStatCell> BuildStatCells(CardDefinition definition, int level, bool isUpgradeable)
        {
            var isEn = After333Localization.IsEnglish;
            var cells = new List<OwnedCardStatCell>(8);
            switch (definition)
            {
                case UnitCardDefinition unit:
                    cells.Add(OwnedCardStatCell.Leveled(isEn ? "ATK" : "공격력", unit.Attack, CardLevelStatRules.ApplyAttackBonus(unit.CardId, unit.Attack, level),
                        OwnedCardStatIconKind.Attack, unit.AttackType, unit.DamageType));
                    cells.Add(OwnedCardStatCell.Leveled(isEn ? "HP" : "체력", unit.Health, CardLevelStatRules.ApplyHpBonus(unit.CardId, unit.Health, level),
                        OwnedCardStatIconKind.Health));
                    cells.Add(OwnedCardStatCell.Text(isEn ? "Physical Def" : "물리 방어력", FormatInt(unit.PhysicalDefense),
                        OwnedCardStatIconKind.PhysicalDefense));
                    cells.Add(OwnedCardStatCell.Text(isEn ? "Magic Def" : "마법 방어력", FormatInt(unit.MagicDefense),
                        OwnedCardStatIconKind.MagicDefense));
                    cells.Add(OwnedCardStatCell.Text(isEn ? "Attack Type" : "공격 방식", FormatAttackType(unit.AttackType),
                        OwnedCardStatIconKind.AttackType, unit.AttackType, unit.DamageType));
                    cells.Add(OwnedCardStatCell.Text(isEn ? "Damage Type" : "피해 종류", FormatDamageType(unit.DamageType),
                        OwnedCardStatIconKind.DamageType, unit.AttackType, unit.DamageType));
                    cells.Add(OwnedCardStatCell.Cost(isEn ? "Cost" : "비용", unit.Cost));
                    cells.Add(OwnedCardStatCell.Text(isEn ? "Move" : "이동", unit.CanMove ? (isEn ? "Yes" : "가능") : (isEn ? "No" : "불가능"),
                        OwnedCardStatIconKind.Move, canMoveHint: unit.CanMove));
                    break;
                case BuildingCardDefinition building:
                    // Only non-attacking buildings exist (user 2026-12-02); buildings never move.
                    cells.Add(OwnedCardStatCell.Leveled(isEn ? "HP" : "체력", building.Health, CardLevelStatRules.ApplyHpBonus(building.CardId, building.Health, level),
                        OwnedCardStatIconKind.Health));
                    cells.Add(OwnedCardStatCell.Text(isEn ? "Physical Def" : "물리 방어력", FormatInt(building.PhysicalDefense),
                        OwnedCardStatIconKind.PhysicalDefense));
                    cells.Add(OwnedCardStatCell.Text(isEn ? "Magic Def" : "마법 방어력", FormatInt(building.MagicDefense),
                        OwnedCardStatIconKind.MagicDefense));
                    cells.Add(OwnedCardStatCell.Cost(isEn ? "Cost" : "비용", building.Cost));
                    cells.Add(OwnedCardStatCell.Text(isEn ? "Move" : "이동", isEn ? "No" : "불가능",
                        OwnedCardStatIconKind.Move, canMoveHint: false));
                    cells.Add(OwnedCardStatCell.Text(isEn ? "Attack" : "공격", building.CanAttack ? (isEn ? "Yes" : "가능") : (isEn ? "No" : "불가능"),
                        OwnedCardStatIconKind.AttackType, AttackType.Melee, DamageType.None, canMoveHint: building.CanAttack));
                    break;
                case WeaponSpellCardDefinition weapon:
                    var resolvedWeaponAttack = WeaponRules.ResolveAttack(weapon.CardId, weapon.Attack, level);
                    cells.Add(isUpgradeable
                        ? OwnedCardStatCell.Leveled(isEn ? "ATK" : "공격력", weapon.Attack, resolvedWeaponAttack,
                            OwnedCardStatIconKind.Attack, weapon.AttackType, weapon.DamageType)
                        : OwnedCardStatCell.Text(isEn ? "ATK" : "공격력", FormatInt(weapon.Attack),
                            OwnedCardStatIconKind.Attack, weapon.AttackType, weapon.DamageType));
                    cells.Add(OwnedCardStatCell.Text(isEn ? "Durability" : "내구도", FormatInt(weapon.Durability),
                        OwnedCardStatIconKind.Durability));
                    cells.Add(OwnedCardStatCell.Text(isEn ? "Attack Type" : "공격 방식", FormatAttackType(weapon.AttackType),
                        OwnedCardStatIconKind.AttackType, weapon.AttackType, weapon.DamageType));
                    cells.Add(OwnedCardStatCell.Text(isEn ? "Damage Type" : "피해 종류", FormatDamageType(weapon.DamageType),
                        OwnedCardStatIconKind.DamageType, weapon.AttackType, weapon.DamageType));
                    cells.Add(OwnedCardStatCell.Cost(isEn ? "Cost" : "비용", weapon.Cost));
                    break;
                default:
                    cells.Add(OwnedCardStatCell.Cost(isEn ? "Cost" : "비용", definition.Cost));
                    if (isUpgradeable && OwnedCardsUpgradeTableData.TryGetEffectValue(definition, level, out var value, out var label))
                    {
                        OwnedCardsUpgradeTableData.TryGetEffectValue(definition, 0, out var baseValue, out _);
                        cells.Add(OwnedCardStatCell.Leveled(EffectCellLabel(label), baseValue, value));
                    }
                    if (definition is TrapSpellCardDefinition trap && HasAnyResource(trap.ActivationCost))
                        cells.Add(OwnedCardStatCell.Cost(isEn ? "Activation Cost" : "발동 비용", trap.ActivationCost));
                    break;
            }

            return cells;
        }

        private static string BuildIncreaseText(CardDefinition definition, int nextLevel)
        {
            var isEn = After333Localization.IsEnglish;
            var table = OwnedCardsUpgradeTableData.Build(definition);
            if (nextLevel < 1 || nextLevel > table.Rows.Count) return string.Empty;
            var row = table.Rows[nextLevel - 1];
            if (definition is UnitCardDefinition || definition is BuildingCardDefinition)
            {
                var parts = new List<string>(2);
                if (row.AttackIncrease != 0) parts.Add((isEn ? "ATK" : "공격력") + FormatSigned(row.AttackIncrease));
                if (row.HpIncrease != 0) parts.Add((isEn ? "HP" : "체력") + FormatSigned(row.HpIncrease));
                return string.Join(" ", parts);
            }

            return row.EffectIncrease == 0 || string.IsNullOrEmpty(table.EffectLabel)
                ? string.Empty
                : ShortEffectLabel(table.EffectLabel) + FormatSigned(row.EffectIncrease);
        }

        internal static bool TryGetEnglishEffect(CardDefinition definition, string cardId, int level, out string text) =>
            TryBuildLeveledEnglishEffect(definition, level, out text) ||
            After333Localization.TryGetLocalizedCardEffectPlainText(cardId, GameLanguage.English, out text);

        private static string BuildEffectText(CardDefinition definition, string effectText, string specialEffectText, int level)
        {
            var isEn = After333Localization.IsEnglish;

            if (isEn && TryGetEnglishEffect(definition, definition.CardId, level, out var enEffect))
            {
                return string.IsNullOrWhiteSpace(enEffect) ? "No Effect" : "Effect\n" + enEffect.Trim();
            }

            var effect = CardStatDisplay.GetEffectText(definition, effectText, level)?.Trim() ?? string.Empty;
            var special = string.IsNullOrWhiteSpace(specialEffectText)
                ? string.Empty
                : CardStatDisplay.GetEffectText(definition, specialEffectText, level)?.Trim() ?? string.Empty;

            // Clean up cards whose validator-locked specialEffectText holds "<ability sentence>\n비행" with empty effectText
            // (e.g. ScoutDrone, PowerSatellite) so they render consistently with FlyingEye / RedDragon.
            if (string.IsNullOrEmpty(effect) && !string.IsNullOrEmpty(special))
            {
                SplitMixedSpecialEffectLines(special, out effect, out special);
            }

            // Omit exact/substring duplicate (e.g. NuclearPowerPlant's validator-locked Legacy line)
            // or redundant standalone "출정" tag when 효과 already begins with "출정:".
            if (!string.IsNullOrEmpty(effect) && !string.IsNullOrEmpty(special))
            {
                if (string.Equals(effect, special, StringComparison.Ordinal) ||
                    effect.IndexOf(special, StringComparison.Ordinal) >= 0)
                {
                    special = string.Empty;
                }
                else if (effect.StartsWith("출정:", StringComparison.Ordinal) || effect.StartsWith("출정 :", StringComparison.Ordinal))
                {
                    special = StripStandaloneLine(special, "출정");
                }
            }

            var builder = new StringBuilder();
            if (!string.IsNullOrEmpty(effect))
            {
                builder.AppendLine(isEn ? "Effect" : "효과");
                builder.AppendLine(effect);
            }

            if (!string.IsNullOrEmpty(special))
            {
                if (builder.Length > 0) builder.AppendLine();
                builder.AppendLine(isEn ? "Special Effect" : "특수효과");
                builder.AppendLine(special);
            }

            return builder.Length == 0 ? (isEn ? "No Effect" : "효과 없음") : builder.ToString().TrimEnd();
        }

        private static void SplitMixedSpecialEffectLines(string rawSpecial, out string extractedEffect, out string remainingSpecial)
        {
            extractedEffect = string.Empty;
            remainingSpecial = rawSpecial;
            var lines = rawSpecial.Replace("\r\n", "\n").Split('\n');
            if (lines.Length < 2) return;

            var effectLines = new List<string>(lines.Length);
            var keywordLines = new List<string>(lines.Length);
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (string.IsNullOrEmpty(line)) continue;
                if (IsShortSpecialKeywordLine(line)) keywordLines.Add(line);
                else effectLines.Add(line);
            }

            if (effectLines.Count > 0 && keywordLines.Count > 0)
            {
                extractedEffect = string.Join("\n", effectLines);
                remainingSpecial = string.Join("\n", keywordLines);
            }
        }

        private static bool IsShortSpecialKeywordLine(string line)
        {
            if (line.Length > 18) return false;
            return line == "비행" || line == "속공" || line == "은신" || line == "관통" || line == "불굴" ||
                   line == "쉴더" || line == "흡혈" || line == "버서커" || line == "소생" || line == "복제" ||
                   line == "출정" || line == "정화" || line == "무기" || line == "이동 불가" ||
                   line.EndsWith("연타", StringComparison.Ordinal) ||
                   line.StartsWith("전력 소모", StringComparison.Ordinal) ||
                   line.StartsWith("전력소모", StringComparison.Ordinal) ||
                   line.StartsWith("주문력", StringComparison.Ordinal);
        }

        private static string StripStandaloneLine(string text, string targetLine)
        {
            var lines = text.Replace("\r\n", "\n").Split('\n');
            var kept = new List<string>(lines.Length);
            for (var i = 0; i < lines.Length; i++)
            {
                var trimmed = lines[i].Trim();
                if (string.IsNullOrEmpty(trimmed) || string.Equals(trimmed, targetLine, StringComparison.Ordinal)) continue;
                kept.Add(trimmed);
            }
            return string.Join("\n", kept);
        }

        private static bool TryBuildLeveledEnglishEffect(CardDefinition definition, int level, out string text)
        {
            text = null;
            if (definition == null || !CardUpgradeRules.IsCardUpgradeable(definition) || definition.CardType != CardType.Spell)
                return false;

            if (definition is DamageSpellCardDefinition dmgSpell && dmgSpell.DamageType != DamageType.None)
            {
                var dmg = CardLevelSpellRules.ApplyDamageBonus(dmgSpell.Damage, level);
                if (string.Equals(dmgSpell.CardId, "firebolt", StringComparison.OrdinalIgnoreCase))
                {
                    text = $"Deal {dmg} magic damage to 1 chosen tile.";
                    return true;
                }
                if (string.Equals(dmgSpell.CardId, "RPG", StringComparison.OrdinalIgnoreCase))
                {
                    text = $"Deal {dmg} physical damage to a chosen summon.";
                    return true;
                }
            }

            if (definition is TrapSpellCardDefinition trap)
            {
                var dmg = CardLevelSpellRules.ApplyDamageBonus(trap.Damage, level);
                if (trap.CardId == SummonTrapCardRules.CardId)
                {
                    text = $"Gold 1 Trap: When the enemy summons a unit, deal {dmg} physical damage to it.";
                    return true;
                }
                if (trap.CardId == ReboundingQiCardRules.CardId)
                {
                    text = $"Qi 2 Trap: When an enemy unit attacks your unit, cancel the attack and deal {dmg} physical damage to it.";
                    return true;
                }
            }

            if (!(definition is ScriptedSpellCardDefinition spell)) return false;

            if (string.Equals(spell.CardId, "Firewall", StringComparison.OrdinalIgnoreCase))
            {
                var dmg = CardLevelSpellRules.ApplyDamageBonus(spell.Damage, level);
                text = $"Choose a 5x1 row. Deal {dmg} magic damage to those tiles now and at the start of the next 2 turns.";
                return true;
            }
            if (spell.CardId == FireSpearRules.CardId)
            {
                var dmg = CardLevelSpellRules.ApplyDamageBonus(spell.Damage, level);
                text = $"Deal {dmg} piercing magic damage to a chosen column.";
                return true;
            }
            if (spell.CardId == MeteorRules.CardId)
            {
                var dmg = CardLevelSpellRules.ApplyDamageBonus(spell.Damage, level);
                text = $"Deal {dmg} magic damage to the entire enemy board.";
                return true;
            }
            if (spell.CardId == EarthquakeRules.CardId)
            {
                var dmg = CardLevelSpellRules.ApplyDamageBonus(spell.Damage, level);
                text = $"Deal {dmg} physical damage to the entire enemy board. Deals 3x damage to buildings.";
                return true;
            }
            if (spell.CardId == NuclearRules.CardId)
            {
                var dmg = CardLevelSpellRules.ApplyDamageBonus(spell.Damage, level);
                text = $"Deal {dmg} fixed damage to the entire enemy board and inflict permanent Fallout (+1 stack, 10 fixed damage per stack at each turn start) on enemy units.";
                return true;
            }
            if (spell.CardId == TimedBombRules.CardId)
            {
                var dmg = CardLevelSpellRules.ApplyDamageBonus(spell.Damage, level);
                text = $"At the start of the 3rd turn from now, deal {dmg} physical damage to all enemy tiles.";
                return true;
            }
            if (spell.CardId == BiochemicalBombRules.CardId)
            {
                var dmg = CardLevelSpellRules.ApplyDamageBonus(spell.Damage, level);
                text = $"Choose a 4x2 area on the enemy board. At the start of the next 4 turns, deal {dmg} fixed damage to those tiles.";
                return true;
            }
            if (spell.CardId == WhitePhosphorusGrenadeRules.CardId)
            {
                var dmg = CardLevelSpellRules.ApplyDamageBonus(spell.Damage, level);
                text = $"Choose a 2x2 area. For 10 turns, deal {dmg} physical damage to those tiles at turn end.";
                return true;
            }
            if (FastingPillRules.IsHealCard(spell.CardId, spell.EffectId))
            {
                var heal = HPPotionRules.GetHealAmount(spell.EffectAmount, level);
                text = $"Restore {heal} HP to a chosen unit.";
                return true;
            }
            if (spell.CardId == DaehwandanCardRules.CardId)
            {
                var bonus = DaehwandanCardRules.GetAttackBonus(spell.EffectAmount, level);
                text = $"Increase your Master's ATK by {bonus}.";
                return true;
            }
            if (spell.CardId == BioEnhancerRules.CardId)
            {
                var bonus = BioEnhancerRules.GetAttackBonus(spell.EffectAmount, level);
                text = $"Increase a chosen non-Master unit's ATK by {bonus}.";
                return true;
            }
            if (spell.CardId == LifeInjectorRules.CardId)
            {
                var bonus = LifeInjectorRules.GetHealthBonus(spell.EffectAmount, level);
                text = $"Increase a chosen unit's Max HP by {bonus}.";
                return true;
            }
            if (spell.CardId == ManaPotionRules.CardId)
            {
                var bonus = ManaPotionRules.GetSpellPowerBonus(spell.EffectAmount, level);
                text = $"Increase Spell Power by {bonus} until end of turn.";
                return true;
            }
            if (spell.CardId == NanoMachineRules.CardId)
            {
                var heal = NanoMachineRules.GetHealAmount(spell.EffectAmount, level);
                text = $"A chosen non-Master unit restores {heal} HP at the end of your turn.";
                return true;
            }
            if (spell.CardId == FrostStormRules.CardId)
            {
                var summonLv = FrostStormRules.GetSummonedFrostLevel(spell.EffectAmount, level);
                text = summonLv > 0 ? $"Summon 3 {new string('★', summonLv)} Frost units." : "Summon 3 Frost units.";
                return true;
            }
            if (spell.CardId == SupereruptionRules.CardId)
            {
                var summonLv = SupereruptionRules.GetSummonedIgnisLevel(spell.EffectAmount, level);
                text = summonLv > 0 ? $"Summon 3 {new string('★', summonLv)} Ignis units." : "Summon 3 Ignis units.";
                return true;
            }

            return false;
        }

        private static string BuildAffiliationLine(CardDefinition definition, CardAffiliation affiliation)
        {
            var line = FormatAffiliation(affiliation);
            if (definition is UnitCardDefinition unit && unit.Races != null && unit.Races.Count > 0)
                line += " · " + FormatUnitRaces(unit.Races);
            return line;
        }

        private static bool HasAnyResource(ResourceSet cost)
        {
            return cost != null && (cost.Mana > 0 || cost.Qi > 0 || cost.Power > 0 || cost.Gold > 0);
        }

        internal static string EffectCellLabel(string tableLabel)
        {
            if (After333Localization.IsEnglish)
            {
                switch (tableLabel)
                {
                    case "물리 피해": return "Damage (Physical)";
                    case "마법 피해": return "Damage (Magic)";
                    case "고정 피해": return "Damage (Fixed)";
                    case "체력 회복량": return "Healing";
                    case "주문력 증가량": return "Spell Power";
                    case "공격력 증가량": return "ATK Bonus";
                    case "마스터 공격력 증가량": return "Master ATK Bonus";
                    case "최대 체력 증가량": return "Max HP Bonus";
                    case "물리 방어력": return "Physical Def Bonus";
                    case "마법 방어력": return "Magic Def Bonus";
                    default: return tableLabel ?? string.Empty;
                }
            }

            switch (tableLabel)
            {
                case "물리 피해": return "피해량 (물리)";
                case "마법 피해": return "피해량 (마법)";
                case "고정 피해": return "피해량 (고정)";
                case "체력 회복량": return "회복량";
                case "주문력 증가량": return "주문력 증가";
                case "공격력 증가량": return "공격력 증가";
                case "마스터 공격력 증가량": return "마스터 공격력 증가";
                case "최대 체력 증가량": return "최대 체력 증가";
                case "물리 방어력": return "물리 방어력 증가";
                case "마법 방어력": return "마법 방어력 증가";
                default: return tableLabel ?? string.Empty;
            }
        }

        internal static string ShortEffectLabel(string tableLabel)
        {
            if (After333Localization.IsEnglish)
            {
                switch (tableLabel)
                {
                    case "물리 피해":
                    case "마법 피해":
                    case "고정 피해":
                        return "Damage";
                    case "체력 회복량": return "Heal";
                    case "주문력 증가량": return "Spell Power";
                    case "공격력 증가량": return "ATK Bonus";
                    case "마스터 공격력 증가량": return "Master ATK";
                    case "최대 체력 증가량": return "Max HP";
                    case "물리 방어력": return "Physical Def";
                    case "마법 방어력": return "Magic Def";
                    default: return tableLabel ?? string.Empty;
                }
            }

            switch (tableLabel)
            {
                case "물리 피해":
                case "마법 피해":
                case "고정 피해":
                    return "피해량";
                case "체력 회복량": return "회복량";
                case "주문력 증가량": return "주문력";
                case "공격력 증가량": return "공격력 증가";
                case "마스터 공격력 증가량": return "마스터 공격력";
                case "최대 체력 증가량": return "최대 체력";
                default: return tableLabel ?? string.Empty;
            }
        }

        public static string FormatRarityLabel(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.Common: return "Common";
                case CardRarity.Uncommon: return "Uncommon";
                case CardRarity.Rare: return "Rare";
                case CardRarity.Unique: return "Unique";
                case CardRarity.Legendary: return "Legendary";
                default: return rarity.ToString();
            }
        }

        public static string FormatResourceName(OwnedCardCostResource resource)
        {
            if (After333Localization.IsEnglish)
            {
                switch (resource)
                {
                    case OwnedCardCostResource.Mana: return "Mana";
                    case OwnedCardCostResource.Qi: return "Qi";
                    case OwnedCardCostResource.Power: return "Power";
                    default: return "Gold";
                }
            }

            switch (resource)
            {
                case OwnedCardCostResource.Mana: return "마나";
                case OwnedCardCostResource.Qi: return "기";
                case OwnedCardCostResource.Power: return "전력";
                default: return "골드";
            }
        }

        public static string FormatAffiliation(CardAffiliation affiliation)
        {
            return After333Localization.GetLocalizedAffiliation(affiliation);
        }

        public static string FormatUnitRaces(IReadOnlyList<UnitRace> races)
        {
            if (races == null || races.Count == 0) return After333Localization.IsEnglish ? "None" : "없음";
            var names = new string[races.Count];
            for (var i = 0; i < races.Count; i++)
            {
                names[i] = After333Localization.GetLocalizedRace(races[i]);
            }

            return string.Join(", ", names);
        }

        private static string FormatAttackType(AttackType attackType)
        {
            if (After333Localization.IsEnglish)
            {
                switch (attackType)
                {
                    case AttackType.Melee: return "Melee";
                    case AttackType.Ranged: return "Ranged";
                    default: return attackType.ToString();
                }
            }

            switch (attackType)
            {
                case AttackType.Melee: return "근거리";
                case AttackType.Ranged: return "원거리";
                default: return attackType.ToString();
            }
        }

        private static string FormatDamageType(DamageType damageType)
        {
            if (After333Localization.IsEnglish)
            {
                switch (damageType)
                {
                    case DamageType.None: return "None";
                    case DamageType.Physical: return "Physical";
                    case DamageType.Magic: return "Magic";
                    case DamageType.Fixed: return "Fixed";
                    default: return damageType.ToString();
                }
            }

            switch (damageType)
            {
                case DamageType.None: return "없음";
                case DamageType.Physical: return "물리";
                case DamageType.Magic: return "마법";
                case DamageType.Fixed: return "고정";
                default: return damageType.ToString();
            }
        }

        private static string FormatInt(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private static string FormatSigned(int value)
        {
            return (value > 0 ? "+" : string.Empty) + value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
