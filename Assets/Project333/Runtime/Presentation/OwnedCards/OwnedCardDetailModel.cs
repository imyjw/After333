using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;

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
        NotUpgradeable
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

    public sealed class OwnedCardStatCell
    {
        private OwnedCardStatCell(string label, string value, IReadOnlyList<OwnedCardCostPart> costParts,
            int baseValue = 0, int bonus = 0)
        {
            Label = label;
            Value = value;
            CostParts = costParts;
            BaseValue = baseValue;
            Bonus = bonus;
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

        public static OwnedCardStatCell Text(string label, string value)
        {
            return new OwnedCardStatCell(label, value, null);
        }

        public static OwnedCardStatCell Leveled(string label, int baseValue, int currentValue)
        {
            return new OwnedCardStatCell(label, currentValue.ToString(CultureInfo.InvariantCulture), null,
                baseValue, currentValue - baseValue);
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
        public string CopyProgressText { get; private set; } = string.Empty;
        public bool ShowsCopyProgressBar { get; private set; }
        public float CopyProgress { get; private set; }
        public IReadOnlyList<OwnedCardStatCell> StatCells { get; private set; } = Array.Empty<OwnedCardStatCell>();
        public string EffectText { get; private set; } = string.Empty;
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
                ButtonTitle = "강화 불가"
            };
        }

        public static OwnedCardDetailModel Build(
            CardDefinition definition,
            string displayName,
            CardRarity rarity,
            CardAffiliation affiliation,
            string effectText,
            string specialEffectText,
            int copyCount,
            int upgradeLevel,
            long availableGold)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));

            var level = Math.Max(0, upgradeLevel);
            var copies = Math.Max(0, copyCount);
            var model = new OwnedCardDetailModel
            {
                Kind = definition is UnitCardDefinition ? OwnedCardDetailKind.Unit
                    : definition is BuildingCardDefinition ? OwnedCardDetailKind.Building
                    : OwnedCardDetailKind.Spell,
                Rarity = rarity,
                RarityLabel = FormatRarityLabel(rarity),
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? definition.CardId : displayName,
                UpgradeLevel = level,
                CopyCount = copies,
                IsUpgradeable = CardUpgradeRules.IsCardUpgradeable(definition)
            };

            model.TypeLabel = model.Kind == OwnedCardDetailKind.Unit ? "유닛"
                : model.Kind == OwnedCardDetailKind.Building ? "건물"
                : definition is TrapSpellCardDefinition ? "마법 · 트랩" : "마법";
            model.AffiliationLine = BuildAffiliationLine(definition, affiliation);
            model.StatCells = BuildStatCells(definition, level, model.IsUpgradeable).AsReadOnly();
            model.EffectText = BuildEffectText(definition, effectText, specialEffectText, level);
            ApplyUpgradeState(model, definition, availableGold);
            return model;
        }

        private static void ApplyUpgradeState(OwnedCardDetailModel model, CardDefinition definition, long availableGold)
        {
            if (!model.IsUpgradeable)
            {
                model.CopyProgressText = $"보유 카드 {model.CopyCount}장";
                model.ButtonState = OwnedCardUpgradeButtonState.NotUpgradeable;
                model.ButtonTitle = "강화 불가";
                return;
            }

            if (!CardUpgradeRules.TryGetNextUpgradeCost(model.UpgradeLevel, out var cost))
            {
                model.CopyProgressText = $"보유 카드 {model.CopyCount}장 · MAX";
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
            model.CopyProgressText = $"보유 카드 {model.CopyCount} / {cost.RequiredCopyCount}";
            model.ShowsCopyProgressBar = true;
            model.CopyProgress = cost.RequiredCopyCount <= 0
                ? 1f
                : Math.Min(1f, model.CopyCount / (float)cost.RequiredCopyCount);
            model.ButtonIncreaseText = BuildIncreaseText(definition, cost.LevelTo);
            model.ButtonShowsGoldCost = true;
            if (model.CopyCount < cost.RequiredCopyCount)
            {
                model.ButtonState = OwnedCardUpgradeButtonState.NotEnoughCards;
                model.ButtonTitle = "카드 부족";
            }
            else if (availableGold < cost.RequiredResourceGold)
            {
                model.ButtonState = OwnedCardUpgradeButtonState.NotEnoughGold;
                model.ButtonTitle = "골드 부족";
            }
            else
            {
                model.ButtonState = OwnedCardUpgradeButtonState.Ready;
                model.ButtonTitle = "Level Up";
            }
        }

        private static List<OwnedCardStatCell> BuildStatCells(CardDefinition definition, int level, bool isUpgradeable)
        {
            var cells = new List<OwnedCardStatCell>(8);
            switch (definition)
            {
                case UnitCardDefinition unit:
                    cells.Add(OwnedCardStatCell.Leveled("공격력", unit.Attack, CardLevelStatRules.ApplyAttackBonus(unit.CardId, unit.Attack, level)));
                    cells.Add(OwnedCardStatCell.Leveled("체력", unit.Health, CardLevelStatRules.ApplyHpBonus(unit.CardId, unit.Health, level)));
                    cells.Add(OwnedCardStatCell.Text("물리 방어력", FormatInt(unit.PhysicalDefense)));
                    cells.Add(OwnedCardStatCell.Text("마법 방어력", FormatInt(unit.MagicDefense)));
                    cells.Add(OwnedCardStatCell.Text("공격 방식", FormatAttackType(unit.AttackType)));
                    cells.Add(OwnedCardStatCell.Text("피해 종류", FormatDamageType(unit.DamageType)));
                    cells.Add(OwnedCardStatCell.Cost("비용", unit.Cost));
                    cells.Add(OwnedCardStatCell.Text("이동", unit.CanMove ? "가능" : "불가능"));
                    break;
                case BuildingCardDefinition building:
                    // Only non-attacking buildings exist (user 2026-12-02); buildings never move.
                    cells.Add(OwnedCardStatCell.Leveled("체력", building.Health, CardLevelStatRules.ApplyHpBonus(building.CardId, building.Health, level)));
                    cells.Add(OwnedCardStatCell.Text("물리 방어력", FormatInt(building.PhysicalDefense)));
                    cells.Add(OwnedCardStatCell.Text("마법 방어력", FormatInt(building.MagicDefense)));
                    cells.Add(OwnedCardStatCell.Cost("비용", building.Cost));
                    cells.Add(OwnedCardStatCell.Text("이동", "불가능"));
                    cells.Add(OwnedCardStatCell.Text("공격", building.CanAttack ? "가능" : "불가능"));
                    break;
                default:
                    cells.Add(OwnedCardStatCell.Cost("비용", definition.Cost));
                    if (isUpgradeable && OwnedCardsUpgradeTableData.TryGetEffectValue(definition, level, out var value, out var label))
                    {
                        OwnedCardsUpgradeTableData.TryGetEffectValue(definition, 0, out var baseValue, out _);
                        cells.Add(OwnedCardStatCell.Leveled(EffectCellLabel(label), baseValue, value));
                    }
                    if (definition is TrapSpellCardDefinition trap && HasAnyResource(trap.ActivationCost))
                        cells.Add(OwnedCardStatCell.Cost("발동 비용", trap.ActivationCost));
                    break;
            }

            return cells;
        }

        private static string BuildIncreaseText(CardDefinition definition, int nextLevel)
        {
            var table = OwnedCardsUpgradeTableData.Build(definition);
            if (nextLevel < 1 || nextLevel > table.Rows.Count) return string.Empty;
            var row = table.Rows[nextLevel - 1];
            if (definition is UnitCardDefinition || definition is BuildingCardDefinition)
            {
                var parts = new List<string>(2);
                if (row.AttackIncrease != 0) parts.Add("공격력" + FormatSigned(row.AttackIncrease));
                if (row.HpIncrease != 0) parts.Add("체력" + FormatSigned(row.HpIncrease));
                return string.Join(" ", parts);
            }

            return row.EffectIncrease == 0 || string.IsNullOrEmpty(table.EffectLabel)
                ? string.Empty
                : ShortEffectLabel(table.EffectLabel) + FormatSigned(row.EffectIncrease);
        }

        private static string BuildEffectText(CardDefinition definition, string effectText, string specialEffectText, int level)
        {
            var builder = new StringBuilder();
            var effect = CardStatDisplay.GetEffectText(definition, effectText, level);
            if (!string.IsNullOrWhiteSpace(effect))
            {
                var showsBaseValue = level > 0 &&
                                     definition.CardId != NuclearRules.CardId &&
                                     definition.CardId != EarthquakeRules.CardId &&
                                     definition.CardId != MeteorRules.CardId &&
                                     CardStatDisplay.TryGetSpellDamage(definition, 0, 0, out _);
                builder.AppendLine(showsBaseValue ? "효과 (기본 수치)" : "효과");
                builder.AppendLine(effect.Trim());
            }

            if (!string.IsNullOrWhiteSpace(specialEffectText))
            {
                if (builder.Length > 0) builder.AppendLine();
                builder.AppendLine("특수효과");
                builder.AppendLine(CardStatDisplay.GetEffectText(definition, specialEffectText, level).Trim());
            }

            return builder.Length == 0 ? "효과 없음" : builder.ToString().TrimEnd();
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
            switch (affiliation)
            {
                case CardAffiliation.Murim: return "무림";
                case CardAffiliation.Fantasy: return "판타지";
                case CardAffiliation.ScienceCivilization: return "과학문명";
                case CardAffiliation.Neutral: return "중립";
                default: return affiliation.ToString();
            }
        }

        public static string FormatUnitRaces(IReadOnlyList<UnitRace> races)
        {
            if (races == null || races.Count == 0) return "없음";
            var names = new string[races.Count];
            for (var i = 0; i < races.Count; i++)
            {
                switch (races[i])
                {
                    case UnitRace.Robot: names[i] = "기계"; break;
                    case UnitRace.Goblin: names[i] = "고블린"; break;
                    case UnitRace.Human: names[i] = "인간"; break;
                    case UnitRace.Dragon: names[i] = "드래곤"; break;
                    case UnitRace.Vampire: names[i] = "뱀파이어"; break;
                    case UnitRace.Undead: names[i] = "언데드"; break;
                    case UnitRace.Orc: names[i] = "오크"; break;
                    case UnitRace.Beast: names[i] = "야수"; break;
                    case UnitRace.Elf: names[i] = "엘프"; break;
                    case UnitRace.Elemental: names[i] = "정령"; break;
                    default: names[i] = races[i].ToString(); break;
                }
            }

            return string.Join(", ", names);
        }

        private static string FormatAttackType(AttackType attackType)
        {
            switch (attackType)
            {
                case AttackType.Melee: return "근거리";
                case AttackType.Ranged: return "원거리";
                default: return attackType.ToString();
            }
        }

        private static string FormatDamageType(DamageType damageType)
        {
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
