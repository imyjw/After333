using System;
using System.Collections.Generic;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;

namespace Project333.Runtime.Presentation.Battle
{
    public enum CombatLogRowKind
    {
        Normal = 0,
        TurnDivider = 1,
        BattleBanner = 2,
    }

    public enum CombatLogRowOwner
    {
        Neutral = 0,
        Player = 1,
        Opponent = 2,
    }

    public enum CombatLogRowTone
    {
        Default = 0,
        Subtle = 1,
        Highlight = 2,
    }

    public enum CombatLogRowIcon
    {
        None = 0,
        Attack = 1,
        Spell = 2,
        Damage = 3,
        Heal = 4,
        Skull = 5,
        Summon = 6,
        Build = 7,
        Move = 8,
        Trap = 9,
        Status = 10,
        Draw = 11,
        Buff = 12,
        Shield = 13,
        ResourceMana = 14,
        ResourceQi = 15,
        ResourcePower = 16,
        ResourceGold = 17,
    }

    public readonly struct CombatLogBadgeSegment
    {
        public CombatLogBadgeSegment(CombatLogRowIcon icon, string text, Color color)
        {
            Icon = icon;
            Text = text ?? string.Empty;
            Color = color;
        }

        public CombatLogRowIcon Icon { get; }
        public string Text { get; }
        public Color Color { get; }
    }

    /// <summary>
    /// Compact card-row representation for the battle combat log (user 2026-12-03, Option 2).
    /// Replaces verbose prose/owner prefixes/coordinates/HP chains with color-coded names,
    /// icons and concise right-side result badges, while keeping long-press card preview intact.
    /// </summary>
    public sealed class CombatLogCompactRowModel
    {
        public const string PlayerNameColorHex = "#8ED4FF";
        public const string OpponentNameColorHex = "#FF9A8B";
        public const string MutedColorHex = "#B7C2D4";

        public static readonly Color PlayerAccentColor = new Color(.31f, .67f, 1f, 1f);
        public static readonly Color OpponentAccentColor = new Color(1f, .37f, .37f, 1f);
        public static readonly Color NeutralAccentColor = new Color(.92f, .78f, .36f, 1f);

        public static readonly Color DefenseBadgeColor = new Color(.51f, .84f, 1f, 1f);
        public static readonly Color PhysicalBadgeColor = new Color(1f, .71f, .29f, 1f);
        public static readonly Color MagicBadgeColor = new Color(.48f, .79f, 1f, 1f);
        public static readonly Color FixedBadgeColor = new Color(.97f, .97f, .99f, 1f);
        public static readonly Color HealBadgeColor = new Color(.45f, .95f, .55f, 1f);
        public static readonly Color DamageSummaryColor = new Color(1f, .55f, .51f);
        public static readonly Color KillBadgeColor = new Color(1f, .44f, .44f, 1f);
        public static readonly Color StatusBadgeColor = new Color(.80f, .66f, 1f, 1f);
        public static readonly Color SubtleBadgeColor = new Color(.74f, .79f, .86f, 1f);
        public static readonly Color ManaColor = new Color(.44f, .78f, 1f, 1f);
        public static readonly Color QiColor = new Color(.48f, .95f, .66f, 1f);
        public static readonly Color PowerColor = new Color(1f, .88f, .40f, 1f);
        public static readonly Color GoldColor = new Color(1f, .79f, .32f, 1f);

        public CombatLogRowKind Kind { get; set; }
        public CombatLogRowOwner Owner { get; set; }
        public CombatLogRowTone Tone { get; set; }
        public CombatLogRowIcon Icon { get; set; }
        public string PrimaryText { get; set; } = string.Empty;
        public string SourceBadgeText { get; set; } = string.Empty;
        public Color SourceBadgeColor { get; set; } = PhysicalBadgeColor;
        public CombatLogRowIcon SourceBadgeIcon { get; set; }
        public bool SourceBadgeUsesSkullIcon
        {
            get => SourceBadgeIcon == CombatLogRowIcon.Skull;
            set { if (value) SourceBadgeIcon = CombatLogRowIcon.Skull; else if (SourceBadgeIcon == CombatLogRowIcon.Skull) SourceBadgeIcon = CombatLogRowIcon.None; }
        }
        public string SecondaryText { get; set; } = string.Empty;
        public string BadgeText { get; set; } = string.Empty;
        public Color BadgeColor { get; set; } = FixedBadgeColor;
        public CombatLogRowIcon BadgeIcon { get; set; }
        public bool BadgeUsesSkullIcon
        {
            get => BadgeIcon == CombatLogRowIcon.Skull;
            set { if (value) BadgeIcon = CombatLogRowIcon.Skull; else if (BadgeIcon == CombatLogRowIcon.Skull) BadgeIcon = CombatLogRowIcon.None; }
        }
        public List<CombatLogBadgeSegment> ExtraBadgeSegments { get; } = new List<CombatLogBadgeSegment>();
        public List<string> LocateRuntimeIds { get; } = new List<string>();
        public bool IsSubRow { get; set; }
        public bool IsKeyEvent { get; set; }
        public string TurnGroupKey { get; set; } = string.Empty;
        public bool IsTurnCollapsed { get; set; }
        public string CollapsedSummaryText { get; set; } = string.Empty;
        public BattleCombatLogEntryDto CustomHoldPreviewEntry { get; set; }
        public int SourceIndex { get; set; } = -1;
        public bool HasHoldPreview { get; set; }
        public string StableKey { get; set; } = string.Empty;
        public bool HasSourceBadge => SourceBadgeIcon != CombatLogRowIcon.None || !string.IsNullOrEmpty(SourceBadgeText);
        public bool HasResultBadge => BadgeIcon != CombatLogRowIcon.None || !string.IsNullOrEmpty(BadgeText) || ExtraBadgeSegments.Count > 0;

        private static readonly HashSet<string> AreaOrMultiTargetSpellCardIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Meteor",
            "Earthquake",
            "Nuclear",
            "Firewall",
            "TimedBomb",
            "BiochemicalBomb",
            "Flashbang",
            "CryoGrenade",
            "WhitePhosphorusGrenade",
            "EMP",
        };

        public static List<CombatLogCompactRowModel> BuildRows(
            IReadOnlyList<BattleCombatLogEntryDto> entries,
            IReadOnlyList<string> fallbackLines,
            Func<string, string> cardNameResolver,
            Func<string, bool> isPowerUpkeepCard = null,
            ISet<string> collapsedTurnKeys = null)
        {
            var rows = new List<CombatLogCompactRowModel>();
            var count = Math.Max(entries != null ? entries.Count : 0, fallbackLines != null ? fallbackLines.Count : 0);
            BuildRangeRows(entries, fallbackLines, 0, count, cardNameResolver, isPowerUpkeepCard, rows);
            return ApplyTurnFoldingAndSummaries(rows, entries, collapsedTurnKeys);
        }

        internal static bool IsSegmentBoundary(BattleCombatLogEntryDto entry)
        {
            if (entry == null) return false;
            return entry.EntryType == BattleCombatLogEntryType.BattleStarted ||
                   entry.EntryType == BattleCombatLogEntryType.TurnStarted ||
                   entry.EntryType == BattleCombatLogEntryType.BattleEnded;
        }

        internal static void BuildRangeRows(
            IReadOnlyList<BattleCombatLogEntryDto> entries,
            IReadOnlyList<string> fallbackLines,
            int rangeStart,
            int rangeEndExclusive,
            Func<string, string> cardNameResolver,
            Func<string, bool> isPowerUpkeepCard,
            List<CombatLogCompactRowModel> rows)
        {
            BattleCombatLogEntryDto previousStructured = null;
            BattleCombatLogEntryDto activeAreaSpell = null;
            var inAttackFollowUp = false;

            for (var i = rangeStart; i < rangeEndExclusive; i++)
            {
                var entry = entries != null && i < entries.Count ? entries[i] : null;
                var fallback = fallbackLines != null && i < fallbackLines.Count ? fallbackLines[i] : string.Empty;

                // User 2026-12-04 (#4): compress 2+ consecutive power-upkeep units of the same owner into 1 summary row.
                if (entry != null && entries != null && isPowerUpkeepCard != null &&
                    TryBuildCompressedPowerUpkeepRow(entries, ref i, ref previousStructured, isPowerUpkeepCard, out var upkeepSummaryRow))
                {
                    activeAreaSpell = null;
                    inAttackFollowUp = false;
                    rows.Add(upkeepSummaryRow);
                    continue;
                }

                // User 2026-12-04 (#8): compress 2+ consecutive card draws of the same owner into 1 summary row.
                if (entry != null && entries != null &&
                    TryBuildCompressedCardDrawRow(entries, ref i, ref previousStructured, out var drawSummaryRow))
                {
                    activeAreaSpell = null;
                    inAttackFollowUp = false;
                    rows.Add(drawSummaryRow);
                    continue;
                }

                // User 2026-12-04 (#4): compress 2+ consecutive moves of the same unit into 1 row ("유닛 이동 [×N]").
                if (entry != null && entries != null &&
                    TryBuildCompressedMoveRow(entries, ref i, ref previousStructured, cardNameResolver, out var moveSummaryRow))
                {
                    activeAreaSpell = null;
                    inAttackFollowUp = false;
                    rows.Add(moveSummaryRow);
                    continue;
                }

                // User 2026-12-04 (#4): group 2+ simultaneous Fallout damage entries on the same board under 1 header + sub-rows.
                if (entry != null && entries != null &&
                    TryBuildGroupedFalloutRows(entries, ref i, ref previousStructured, cardNameResolver, isPowerUpkeepCard, out var falloutGroupRows))
                {
                    activeAreaSpell = null;
                    inAttackFollowUp = false;
                    for (var f = 0; f < falloutGroupRows.Count; f++) rows.Add(falloutGroupRows[f]);
                    continue;
                }

                var startIndex = i;
                var row = BuildRow(entry, previousStructured, fallback, i, cardNameResolver, isPowerUpkeepCard);
                if (entry != null) previousStructured = entry;
                if (row != null)
                {
                    var originalEntry = entry;
                    if (entry != null && entries != null)
                    {
                        row = TryMergeSingleActionFollowUps(
                            row, entry, entries, ref i, ref previousStructured, cardNameResolver, isPowerUpkeepCard);
                        PopulateLocateRuntimeIdsForRange(row, entries, startIndex, i);
                    }
                    else if (originalEntry != null)
                    {
                        AddUniqueLocateIds(row.LocateRuntimeIds, CollectLocateRuntimeIds(originalEntry));
                    }

                    if (originalEntry != null && IsDecisiveKeyEvent(originalEntry, row))
                    {
                        row.IsKeyEvent = true;
                    }

                    ApplySubRowGrouping(row, originalEntry, rows.Count > 0, ref activeAreaSpell, ref inAttackFollowUp);
                    rows.Add(row);
                }
            }
        }

        // User 2026-12-04 (#8): compress 2+ consecutive CardDrawn entries of the same owner into 1 row
        // while keeping long-press preview of all drawn cards (or card backs for opponent).
        private static bool TryBuildCompressedCardDrawRow(
            IReadOnlyList<BattleCombatLogEntryDto> entries,
            ref int index,
            ref BattleCombatLogEntryDto previousStructured,
            out CombatLogCompactRowModel summaryRow)
        {
            summaryRow = null;
            var first = entries[index];
            if (first == null || first.EntryType != BattleCombatLogEntryType.CardDrawn)
            {
                return false;
            }

            var end = index;
            var drawCount = 0;
            var totalCards = 0;
            BattleCombatLogCardSnapshotDto firstSourcePreview = null;
            var drawnPreviews = new List<BattleCombatLogCardSnapshotDto>();

            while (end < entries.Count)
            {
                var candidate = entries[end];
                if (candidate == null ||
                    candidate.EntryType != BattleCombatLogEntryType.CardDrawn ||
                    candidate.SourceOwnerId != first.SourceOwnerId)
                {
                    break;
                }

                drawCount++;
                totalCards += Math.Max(1, candidate.Amount);
                if (firstSourcePreview == null && candidate.SourcePreview != null)
                {
                    firstSourcePreview = candidate.SourcePreview;
                }

                if (candidate.TargetPreviews != null && candidate.TargetPreviews.Count > 0)
                {
                    for (var p = 0; p < candidate.TargetPreviews.Count; p++)
                    {
                        if (candidate.TargetPreviews[p] != null) drawnPreviews.Add(candidate.TargetPreviews[p]);
                    }
                }
                else if (candidate.TargetPreview != null)
                {
                    drawnPreviews.Add(candidate.TargetPreview);
                }

                end++;
            }

            if (drawCount < 2)
            {
                return false;
            }

            BattleCombatLogEntryDto customPreview = null;
            if (drawnPreviews.Count > 0)
            {
                customPreview = new BattleCombatLogEntryDto
                {
                    Sequence = first.Sequence,
                    EntryType = BattleCombatLogEntryType.CardDrawn,
                    SourceOwnerId = first.SourceOwnerId,
                    TargetOwnerId = first.SourceOwnerId,
                    SourceCardId = first.SourceCardId,
                    Amount = totalCards,
                    SourcePreview = firstSourcePreview ?? BattleCombatLogCardSnapshotDto.CreateCardBack(),
                    TargetPreviews = drawnPreviews,
                };
            }

            summaryRow = new CombatLogCompactRowModel
            {
                Kind = CombatLogRowKind.Normal,
                Owner = ToRowOwner(first.SourceOwnerId),
                Tone = CombatLogRowTone.Default,
                Icon = CombatLogRowIcon.Draw,
                PrimaryText = ColorizeName(After333Localization.Tf("battle.row_draws", drawCount), first.SourceOwnerId),
                BadgeText = After333Localization.Tf("battle.row_draw_badge", totalCards),
                BadgeColor = MagicBadgeColor,
                SourceIndex = index,
                HasHoldPreview = customPreview != null && customPreview.HasHoldPreview,
                CustomHoldPreviewEntry = customPreview,
                StableKey = $"draw-group:{first.Sequence}:{entries[end - 1].Sequence}:{drawCount}:{totalCards}",
            };

            previousStructured = entries[end - 1];
            index = end - 1;
            return true;
        }

        // User 2026-12-04 (#3): decisive battle-turning rows get a brighter, more vivid left color stripe.
        private static bool IsDecisiveKeyEvent(BattleCombatLogEntryDto entry, CombatLogCompactRowModel row)
        {
            if (entry == null || row == null || row.Kind != CombatLogRowKind.Normal) return false;
            if (entry.TargetRemoved || entry.SourceRemoved) return true;
            if (row.BadgeIcon == CombatLogRowIcon.Skull || row.SourceBadgeIcon == CombatLogRowIcon.Skull) return true;
            if (entry.EntryType == BattleCombatLogEntryType.DestroyedByMark ||
                entry.EntryType == BattleCombatLogEntryType.OccupantRemoved ||
                entry.EntryType == BattleCombatLogEntryType.TrapTriggered ||
                entry.EntryType == BattleCombatLogEntryType.EndureTriggered ||
                entry.EntryType == BattleCombatLogEntryType.DemonKingRevived)
            {
                return true;
            }

            if ((entry.EntryType == BattleCombatLogEntryType.Attack || entry.EntryType == BattleCombatLogEntryType.Damage) &&
                string.Equals(entry.TargetCardId, "Master", StringComparison.OrdinalIgnoreCase) &&
                !entry.TargetDamagePrevented &&
                entry.TargetHpHistory != null && entry.TargetHpHistory.Count >= 2 &&
                entry.TargetHpHistory[entry.TargetHpHistory.Count - 1] < entry.TargetHpHistory[0])
            {
                return true;
            }

            return false;
        }

        private static bool TryBuildCompressedPowerUpkeepRow(
            IReadOnlyList<BattleCombatLogEntryDto> entries,
            ref int index,
            ref BattleCombatLogEntryDto previousStructured,
            Func<string, bool> isPowerUpkeepCard,
            out CombatLogCompactRowModel summaryRow)
        {
            summaryRow = null;
            var first = entries[index];
            if (first == null ||
                first.EntryType != BattleCombatLogEntryType.ResourceSpent ||
                !isPowerUpkeepCard(first.SourceCardId))
            {
                return false;
            }

            var end = index;
            var distinctUnits = 0;
            string lastUnitKey = null;
            var totalPower = 0;
            var totalGold = 0;
            var totalMana = 0;
            var totalQi = 0;
            var unitPreviews = new List<BattleCombatLogCardSnapshotDto>();

            while (end < entries.Count)
            {
                var candidate = entries[end];
                if (candidate == null ||
                    candidate.EntryType != BattleCombatLogEntryType.ResourceSpent ||
                    candidate.SourceOwnerId != first.SourceOwnerId ||
                    !isPowerUpkeepCard(candidate.SourceCardId))
                {
                    break;
                }

                var unitKey = !string.IsNullOrWhiteSpace(candidate.SourcePreview?.RuntimeId)
                    ? candidate.SourcePreview.RuntimeId
                    : $"{candidate.SourceCardId}#{end}";
                if (end == index || !string.Equals(unitKey, lastUnitKey, StringComparison.Ordinal) &&
                    !string.Equals(candidate.SourceCardId, entries[end - 1].SourceCardId, StringComparison.OrdinalIgnoreCase))
                {
                    distinctUnits++;
                    lastUnitKey = unitKey;
                    if (candidate.SourcePreview != null) unitPreviews.Add(candidate.SourcePreview.Clone());
                }
                else if (unitPreviews.Count == 0 && candidate.SourcePreview != null)
                {
                    unitPreviews.Add(candidate.SourcePreview.Clone());
                }

                var amt = Math.Max(0, candidate.Amount);
                switch (candidate.ResourceType)
                {
                    case BattleCombatLogResourceType.Power: totalPower += amt; break;
                    case BattleCombatLogResourceType.Gold: totalGold += amt; break;
                    case BattleCombatLogResourceType.Mana: totalMana += amt; break;
                    case BattleCombatLogResourceType.Qi: totalQi += amt; break;
                }

                end++;
            }

            if (distinctUnits < 2)
            {
                return false;
            }

            var segments = new List<CombatLogBadgeSegment>();
            if (totalPower > 0) segments.Add(new CombatLogBadgeSegment(CombatLogRowIcon.ResourcePower, $"-{totalPower}", PowerColor));
            if (totalGold > 0) segments.Add(new CombatLogBadgeSegment(CombatLogRowIcon.ResourceGold, $"-{totalGold}", GoldColor));
            if (totalMana > 0) segments.Add(new CombatLogBadgeSegment(CombatLogRowIcon.ResourceMana, $"-{totalMana}", ManaColor));
            if (totalQi > 0) segments.Add(new CombatLogBadgeSegment(CombatLogRowIcon.ResourceQi, $"-{totalQi}", QiColor));

            BattleCombatLogEntryDto previewEntry = null;
            if (unitPreviews.Count > 0)
            {
                previewEntry = new BattleCombatLogEntryDto
                {
                    EntryType = BattleCombatLogEntryType.SpellCast,
                    SourceOwnerId = first.SourceOwnerId,
                    TargetOwnerId = first.SourceOwnerId,
                    SourceCardId = first.SourceCardId,
                    SourcePreview = unitPreviews[0].Clone(),
                    TargetPreviews = unitPreviews
                };
            }

            summaryRow = new CombatLogCompactRowModel
            {
                Kind = CombatLogRowKind.Normal,
                Owner = ToRowOwner(first.SourceOwnerId),
                Tone = CombatLogRowTone.Subtle,
                Icon = CombatLogRowIcon.ResourcePower,
                PrimaryText = ColorizeName(After333Localization.Tf("battle.row_upkeep", distinctUnits), first.SourceOwnerId),
                SourceIndex = index,
                HasHoldPreview = previewEntry != null && previewEntry.HasHoldPreview,
                CustomHoldPreviewEntry = previewEntry,
                StableKey = $"upkeep:{first.Sequence}:{distinctUnits}:{totalPower}:{totalGold}"
            };

            if (segments.Count > 0)
            {
                summaryRow.BadgeIcon = segments[0].Icon;
                summaryRow.BadgeText = segments[0].Text;
                summaryRow.BadgeColor = segments[0].Color;
                for (var s = 1; s < segments.Count; s++)
                {
                    summaryRow.ExtraBadgeSegments.Add(segments[s]);
                }
            }

            for (var u = 0; u < unitPreviews.Count; u++)
            {
                TryAddBoardOccupantPreviewId(summaryRow.LocateRuntimeIds, unitPreviews[u]);
            }

            previousStructured = entries[end - 1];
            index = end - 1;
            return true;
        }

        // User 2026-12-04 (#4): compress 2+ consecutive moves by the same unit (chained coordinates when available).
        private static bool TryBuildCompressedMoveRow(
            IReadOnlyList<BattleCombatLogEntryDto> entries,
            ref int index,
            ref BattleCombatLogEntryDto previousStructured,
            Func<string, string> cardNameResolver,
            out CombatLogCompactRowModel summaryRow)
        {
            summaryRow = null;
            var first = entries[index];
            if (first == null || first.EntryType != BattleCombatLogEntryType.OccupantMoved)
            {
                return false;
            }

            var end = index + 1;
            var moveCount = 1;
            var last = first;
            while (end < entries.Count)
            {
                var candidate = entries[end];
                if (candidate == null ||
                    candidate.EntryType != BattleCombatLogEntryType.OccupantMoved ||
                    candidate.SourceOwnerId != first.SourceOwnerId ||
                    !string.Equals(candidate.SourceCardId, first.SourceCardId, StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }

                // If coordinates are present, require a chained move (prev.TargetCoord == next.SourceCoord)
                // so two different copies of the same card don't merge falsely.
                if (last.TargetCoord != null && candidate.SourceCoord != null &&
                    (last.TargetCoord.Column != candidate.SourceCoord.Column ||
                     last.TargetCoord.Row != candidate.SourceCoord.Row))
                {
                    break;
                }

                moveCount++;
                last = candidate;
                end++;
            }

            if (moveCount < 2)
            {
                return false;
            }

            var sourceName = ResolveCardName(first.SourceCardId, cardNameResolver);
            var coloredSource = ColorizeName(sourceName, first.SourceOwnerId);
            summaryRow = new CombatLogCompactRowModel
            {
                Kind = CombatLogRowKind.Normal,
                Owner = ToRowOwner(first.SourceOwnerId),
                Tone = CombatLogRowTone.Subtle,
                Icon = CombatLogRowIcon.Move,
                PrimaryText = After333Localization.Tf("battle.row_moved", coloredSource),
                BadgeText = $"×{moveCount}",
                BadgeColor = SubtleBadgeColor,
                SourceIndex = index,
                HasHoldPreview = false,
                StableKey = $"move-group:{first.Sequence}:{last.Sequence}:{moveCount}",
            };
            AddUniqueLocateIds(summaryRow.LocateRuntimeIds, CollectLocateRuntimeIds(last));

            previousStructured = last;
            index = end - 1;
            return true;
        }

        // User 2026-12-04 (#4): group 2+ simultaneous Fallout damage entries on the same board under 1 header + sub-rows.
        private static bool TryBuildGroupedFalloutRows(
            IReadOnlyList<BattleCombatLogEntryDto> entries,
            ref int index,
            ref BattleCombatLogEntryDto previousStructured,
            Func<string, string> cardNameResolver,
            Func<string, bool> isPowerUpkeepCard,
            out List<CombatLogCompactRowModel> groupRows)
        {
            groupRows = null;
            var first = entries[index];
            if (first == null ||
                first.EntryType != BattleCombatLogEntryType.Damage ||
                first.ValueCause != BattleValueChangeCause.Fallout)
            {
                return false;
            }

            var end = index;
            var totalDamage = 0;
            var hitCount = 0;
            var anyKill = false;
            var targetPreviews = new List<BattleCombatLogCardSnapshotDto>();
            var childRows = new List<CombatLogCompactRowModel>();

            while (end < entries.Count)
            {
                var candidate = entries[end];
                if (candidate == null ||
                    candidate.EntryType != BattleCombatLogEntryType.Damage ||
                    candidate.ValueCause != BattleValueChangeCause.Fallout ||
                    candidate.TargetOwnerId != first.TargetOwnerId)
                {
                    break;
                }

                hitCount++;
                if (candidate.TargetHpHistory != null && candidate.TargetHpHistory.Count >= 2)
                {
                    var delta = candidate.TargetHpHistory[0] - candidate.TargetHpHistory[candidate.TargetHpHistory.Count - 1];
                    if (delta > 0) totalDamage += delta;
                }
                else if (candidate.Amount > 0 && !candidate.TargetDamagePrevented)
                {
                    totalDamage += candidate.Amount;
                }

                if (candidate.TargetRemoved) anyKill = true;
                if (candidate.TargetPreview != null) targetPreviews.Add(candidate.TargetPreview.Clone());

                var childRow = BuildRow(candidate, end > index ? entries[end - 1] : previousStructured, string.Empty, end, cardNameResolver, isPowerUpkeepCard);
                if (childRow != null)
                {
                    childRow.IsSubRow = true;
                    childRow.IsKeyEvent = IsDecisiveKeyEvent(candidate, childRow);
                    AddUniqueLocateIds(childRow.LocateRuntimeIds, CollectLocateRuntimeIds(candidate));
                    childRows.Add(childRow);
                }

                end++;
            }

            if (hitCount < 2)
            {
                return false;
            }

            BattleCombatLogEntryDto headerPreview = null;
            if (first.SourcePreview != null && targetPreviews.Count > 0)
            {
                headerPreview = new BattleCombatLogEntryDto
                {
                    Sequence = first.Sequence,
                    EntryType = BattleCombatLogEntryType.Damage,
                    SourceOwnerId = first.SourceOwnerId,
                    TargetOwnerId = first.TargetOwnerId,
                    SourceCardId = first.SourceCardId,
                    ValueCause = BattleValueChangeCause.Fallout,
                    SourcePreview = first.SourcePreview.Clone(),
                    TargetPreviews = targetPreviews,
                };
            }

            var headerRow = new CombatLogCompactRowModel
            {
                Kind = CombatLogRowKind.Normal,
                Owner = ToRowOwner(first.TargetOwnerId),
                Tone = CombatLogRowTone.Default,
                Icon = CombatLogRowIcon.Damage,
                PrimaryText = After333Localization.T("battle.row_fallout"),
                BadgeText = totalDamage > 0
                    ? After333Localization.Tf("battle.row_hits_damage", hitCount, totalDamage)
                    : After333Localization.Tf("battle.row_hits", hitCount),
                BadgeColor = totalDamage > 0 ? DamageSummaryColor : FixedBadgeColor,
                SourceIndex = index,
                HasHoldPreview = headerPreview != null && headerPreview.HasHoldPreview,
                CustomHoldPreviewEntry = headerPreview,
                IsKeyEvent = anyKill,
                StableKey = $"fallout-group:{first.Sequence}:{entries[end - 1].Sequence}:{hitCount}:{totalDamage}",
            };

            for (var c = 0; c < childRows.Count; c++)
            {
                AddUniqueLocateIds(headerRow.LocateRuntimeIds, childRows[c].LocateRuntimeIds);
            }

            groupRows = new List<CombatLogCompactRowModel>(childRows.Count + 1) { headerRow };
            for (var c = 0; c < childRows.Count; c++) groupRows.Add(childRows[c]);

            previousStructured = entries[end - 1];
            index = end - 1;
            return true;
        }

        // User 2026-12-04 (AG-20261204-14): collect ONLY genuine board-occupant RuntimeIds for tap-to-locate.
        // Excludes non-board events (CardDrawn, TrapInstalled, spell tick), spells, hand copies, and any side
        // that died in this entry while keeping surviving involved occupants.
        public static List<string> CollectLocateRuntimeIds(BattleCombatLogEntryDto entry)
        {
            var ids = new List<string>();
            if (entry == null) return ids;

            switch (entry.EntryType)
            {
                case BattleCombatLogEntryType.BattleStarted:
                case BattleCombatLogEntryType.TurnStarted:
                case BattleCombatLogEntryType.TurnEnded:
                case BattleCombatLogEntryType.TurnTimedOut:
                case BattleCombatLogEntryType.BattleEnded:
                case BattleCombatLogEntryType.UpgradeApplied:
                case BattleCombatLogEntryType.CardDrawn:
                case BattleCombatLogEntryType.HandFullDiscarded:
                case BattleCombatLogEntryType.TrapInstalled:
                case BattleCombatLogEntryType.TimedBombCountdown:
                case BattleCombatLogEntryType.PersistentEffectTriggered:
                case BattleCombatLogEntryType.OccupantRemoved:
                    return ids;

                case BattleCombatLogEntryType.DestroyedByMark:
                    // Target was destroyed by mark; keep source only if it is a surviving board occupant.
                    if (!entry.SourceRemoved) TryAddBoardOccupantPreviewId(ids, entry.SourcePreview);
                    return ids;

                case BattleCombatLogEntryType.CardGenerated:
                    // Only the generator occupant on the board (e.g. GigaFactory / RobotFactory), never the hand copy.
                    if (!entry.SourceRemoved) TryAddBoardOccupantPreviewId(ids, entry.SourcePreview);
                    return ids;

                case BattleCombatLogEntryType.SpellCast:
                case BattleCombatLogEntryType.TrapTriggered:
                    // Source is a spell/trap card; only include surviving board-occupant targets.
                    if (!entry.TargetRemoved) TryAddBoardOccupantPreviewId(ids, entry.TargetPreview);
                    if (entry.TargetPreviews != null)
                    {
                        for (var i = 0; i < entry.TargetPreviews.Count; i++)
                            TryAddBoardOccupantPreviewId(ids, entry.TargetPreviews[i]);
                    }
                    return ids;

                case BattleCombatLogEntryType.ResourceGained:
                case BattleCombatLogEntryType.ResourceSpent:
                    // Exclude generic Master turn-start resource ticks or spell cards.
                    if (string.IsNullOrWhiteSpace(entry.SourceCardId) ||
                        string.Equals(entry.SourceCardId, "Master", StringComparison.OrdinalIgnoreCase))
                    {
                        return ids;
                    }

                    if (!entry.SourceRemoved) TryAddBoardOccupantPreviewId(ids, entry.SourcePreview);
                    return ids;

                default:
                    if (!entry.SourceRemoved) TryAddBoardOccupantPreviewId(ids, entry.SourcePreview);
                    if (!entry.TargetRemoved) TryAddBoardOccupantPreviewId(ids, entry.TargetPreview);
                    if (entry.TargetPreviews != null)
                    {
                        for (var i = 0; i < entry.TargetPreviews.Count; i++)
                            TryAddBoardOccupantPreviewId(ids, entry.TargetPreviews[i]);
                    }
                    return ids;
            }
        }

        private static void PopulateLocateRuntimeIdsForRange(
            CombatLogCompactRowModel row,
            IReadOnlyList<BattleCombatLogEntryDto> entries,
            int startIndex,
            int endIndex)
        {
            if (row == null || entries == null) return;
            row.LocateRuntimeIds.Clear();
            if (row.Kind != CombatLogRowKind.Normal) return;

            for (var idx = startIndex; idx <= endIndex && idx < entries.Count; idx++)
            {
                var candidate = entries[idx];
                if (candidate == null) continue;
                AddUniqueLocateIds(row.LocateRuntimeIds, CollectLocateRuntimeIds(candidate));
            }
        }

        private static void TryAddBoardOccupantPreviewId(List<string> ids, BattleCombatLogCardSnapshotDto preview)
        {
            if (preview == null ||
                !preview.HasCombatStats ||
                preview.Died ||
                string.IsNullOrWhiteSpace(preview.RuntimeId) ||
                string.Equals(preview.CardId, BattleCombatLogCardSnapshotDto.CardBackCardId, StringComparison.Ordinal))
            {
                return;
            }

            if (!ids.Contains(preview.RuntimeId))
            {
                ids.Add(preview.RuntimeId);
            }
        }

        private static void AddUniqueLocateIds(List<string> dest, IReadOnlyList<string> source)
        {
            if (dest == null || source == null) return;
            for (var i = 0; i < source.Count; i++)
            {
                var id = source[i];
                if (!string.IsNullOrWhiteSpace(id) && !dest.Contains(id))
                {
                    dest.Add(id);
                }
            }
        }

        internal static void PopulateTurnDividerSummary(
            CombatLogCompactRowModel divider,
            IReadOnlyList<CombatLogCompactRowModel> turnRows,
            int turnRowsStartIndex,
            IReadOnlyList<BattleCombatLogEntryDto> entries)
        {
            if (divider == null) return;
            var actionCount = 0;
            var totalDamage = 0;
            var killCount = 0;
            for (var r = turnRowsStartIndex; r < turnRows.Count; r++)
            {
                var item = turnRows[r];
                if (item.Kind != CombatLogRowKind.Normal) continue;
                item.TurnGroupKey = divider.TurnGroupKey;
                if (!item.IsSubRow) actionCount++;
                if (entries != null && item.SourceIndex >= 0 && item.SourceIndex < entries.Count)
                {
                    var src = entries[item.SourceIndex];
                    if (src != null)
                    {
                        if (src.EntryType == BattleCombatLogEntryType.Attack)
                        {
                            totalDamage += ComputeDamageDelta(src.TargetHpHistory, src.TargetPreview);
                            totalDamage += ComputeDamageDelta(src.SourceHpHistory, src.SourcePreview);
                            if (src.TargetRemoved) killCount++;
                            if (src.SourceRemoved) killCount++;
                        }
                        else if (src.EntryType == BattleCombatLogEntryType.Damage)
                        {
                            totalDamage += src.Amount > 0 ? src.Amount : ComputeDamageDelta(src.TargetHpHistory, src.TargetPreview);
                            if (src.TargetRemoved) killCount++;
                        }
                        else if (src.EntryType == BattleCombatLogEntryType.DestroyedByMark ||
                                 src.EntryType == BattleCombatLogEntryType.OccupantRemoved)
                        {
                            killCount++;
                        }
                    }
                }
            }

            var parts = new List<string>(3);
            if (actionCount > 0) parts.Add(After333Localization.Tf("battle.row_actions", actionCount));
            if (totalDamage > 0) parts.Add(After333Localization.Tf("battle.row_damage", totalDamage));
            if (killCount > 0) parts.Add(After333Localization.Tf("battle.row_kills", killCount));
            divider.CollapsedSummaryText = parts.Count > 0
                ? $"{divider.PrimaryText} — {string.Join(" · ", parts)}"
                : After333Localization.Tf("battle.row_collapsed", divider.PrimaryText);
        }

        private static List<CombatLogCompactRowModel> ApplyTurnFoldingAndSummaries(
            List<CombatLogCompactRowModel> rows,
            IReadOnlyList<BattleCombatLogEntryDto> entries,
            ISet<string> collapsedTurnKeys)
        {
            if (rows == null || rows.Count == 0) return rows;

            var result = new List<CombatLogCompactRowModel>(rows.Count);
            CombatLogCompactRowModel currentDivider = null;
            var currentTurnRows = new List<CombatLogCompactRowModel>();

            void FlushTurn()
            {
                if (currentDivider == null) return;
                PopulateTurnDividerSummary(currentDivider, currentTurnRows, 0, entries);

                var isCollapsed = collapsedTurnKeys != null &&
                                  !string.IsNullOrEmpty(currentDivider.TurnGroupKey) &&
                                  collapsedTurnKeys.Contains(currentDivider.TurnGroupKey);
                currentDivider.IsTurnCollapsed = isCollapsed;
                result.Add(currentDivider);
                if (!isCollapsed)
                {
                    for (var r = 0; r < currentTurnRows.Count; r++) result.Add(currentTurnRows[r]);
                }

                currentDivider = null;
                currentTurnRows.Clear();
            }

            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Kind == CombatLogRowKind.TurnDivider)
                {
                    FlushTurn();
                    currentDivider = row;
                    continue;
                }

                if (row.Kind == CombatLogRowKind.BattleBanner)
                {
                    FlushTurn();
                    result.Add(row);
                    continue;
                }

                if (currentDivider != null)
                {
                    row.TurnGroupKey = currentDivider.TurnGroupKey;
                    currentTurnRows.Add(row);
                }
                else
                {
                    result.Add(row);
                }
            }

            FlushTurn();
            return result;
        }

        // User 2026-12-04 (#4, AG-20261204-14): visually indent child outcome rows under area spells,
        // normal attacks, and NuclearPowerPlant destruction explosions.
        private static void ApplySubRowGrouping(
            CombatLogCompactRowModel row,
            BattleCombatLogEntryDto entry,
            bool hasPrecedingRow,
            ref BattleCombatLogEntryDto activeAreaSpell,
            ref bool inAttackFollowUp)
        {
            if (row == null || entry == null || row.Kind != CombatLogRowKind.Normal)
            {
                activeAreaSpell = null;
                inAttackFollowUp = false;
                return;
            }

            // NuclearPowerPlant explosion damage rows indent directly underneath the row where it died.
            if (hasPrecedingRow &&
                entry.EntryType == BattleCombatLogEntryType.Damage &&
                (entry.ValueCause == BattleValueChangeCause.NuclearPowerPlant ||
                 string.Equals(entry.SourceCardId, "NuclearPowerPlant", StringComparison.OrdinalIgnoreCase)))
            {
                row.IsSubRow = true;
                return;
            }

            if (entry.EntryType == BattleCombatLogEntryType.SpellCast &&
                AreaOrMultiTargetSpellCardIds.Contains(entry.SourceCardId ?? string.Empty))
            {
                activeAreaSpell = entry;
                inAttackFollowUp = false;
                return;
            }

            if (entry.EntryType == BattleCombatLogEntryType.Attack)
            {
                activeAreaSpell = null;
                inAttackFollowUp = true;
                return;
            }

            if (activeAreaSpell != null)
            {
                var sameAreaSpell = entry.SourceOwnerId == activeAreaSpell.SourceOwnerId &&
                    string.Equals(entry.SourceCardId, activeAreaSpell.SourceCardId, StringComparison.OrdinalIgnoreCase);
                var isAreaChild =
                    (sameAreaSpell && (entry.EntryType == BattleCombatLogEntryType.Damage ||
                                       entry.EntryType == BattleCombatLogEntryType.PersistentEffectTriggered)) ||
                    (IsAreaStatusSpellCardId(activeAreaSpell.SourceCardId) &&
                     (IsSingleStatusAppliedType(entry.EntryType) ||
                      entry.EntryType == BattleCombatLogEntryType.HidingRevealed));
                if (isAreaChild)
                {
                    row.IsSubRow = true;
                    return;
                }

                activeAreaSpell = null;
            }

            if (inAttackFollowUp)
            {
                var isAttackSubEffect =
                    (entry.EntryType == BattleCombatLogEntryType.Healing && entry.ValueCause == BattleValueChangeCause.LifeSteal) ||
                    (entry.EntryType == BattleCombatLogEntryType.Damage && entry.ValueCause == BattleValueChangeCause.Piercing) ||
                    entry.EntryType == BattleCombatLogEntryType.HidingRevealed ||
                    entry.EntryType == BattleCombatLogEntryType.EndureTriggered ||
                    entry.EntryType == BattleCombatLogEntryType.HeroGrowth ||
                    entry.EntryType == BattleCombatLogEntryType.DemonKingRevivalStarted ||
                    entry.EntryType == BattleCombatLogEntryType.ShielderRedirected ||
                    entry.EntryType == BattleCombatLogEntryType.HuanShuRedirected;
                if (isAttackSubEffect)
                {
                    row.IsSubRow = true;
                    return;
                }

                inAttackFollowUp = false;
            }
        }

        private static bool IsAreaStatusSpellCardId(string cardId)
        {
            return string.Equals(cardId, "CryoGrenade", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(cardId, "Flashbang", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(cardId, "EMP", StringComparison.OrdinalIgnoreCase);
        }

        private static CombatLogCompactRowModel TryMergeSingleActionFollowUps(
            CombatLogCompactRowModel row,
            BattleCombatLogEntryDto entry,
            IReadOnlyList<BattleCombatLogEntryDto> entries,
            ref int index,
            ref BattleCombatLogEntryDto previousStructured,
            Func<string, string> cardNameResolver,
            Func<string, bool> isPowerUpkeepCard)
        {
            switch (entry.EntryType)
            {
                case BattleCombatLogEntryType.ActiveEffectActivated:
                    MergeActiveEffectFollowUps(row, entry, entries, ref index, ref previousStructured, cardNameResolver);
                    return row;

                case BattleCombatLogEntryType.UnitSummoned:
                case BattleCombatLogEntryType.BuildingConstructed:
                    MergeSummonStatusFollowUps(row, entry, entries, ref index, ref previousStructured);
                    return row;

                case BattleCombatLogEntryType.SpellCast:
                    return MergeSingleTargetSpellFollowUps(
                        row, entry, entries, ref index, ref previousStructured, cardNameResolver, isPowerUpkeepCard);

                case BattleCombatLogEntryType.TrapTriggered:
                    MergeTrapDamageFollowUp(row, entry, entries, ref index, ref previousStructured, cardNameResolver, isPowerUpkeepCard);
                    return row;

                case BattleCombatLogEntryType.ResourceSpent:
                    MergeSplitResourceSpentFollowUps(row, entry, entries, ref index, ref previousStructured);
                    return row;

                default:
                    return row;
            }
        }

        private static void MergeActiveEffectFollowUps(
            CombatLogCompactRowModel row,
            BattleCombatLogEntryDto entry,
            IReadOnlyList<BattleCombatLogEntryDto> entries,
            ref int index,
            ref BattleCombatLogEntryDto previousStructured,
            Func<string, string> cardNameResolver)
        {
            // 1) Merge consecutive same-card ResourceSpent / ResourceGained (e.g. 발전소: 액티브 🪙-1 ⚡+2)
            while (index + 1 < entries.Count)
            {
                var next = entries[index + 1];
                if (next == null ||
                    (next.EntryType != BattleCombatLogEntryType.ResourceSpent &&
                     next.EntryType != BattleCombatLogEntryType.ResourceGained) ||
                    next.SourceOwnerId != entry.SourceOwnerId ||
                    !string.Equals(next.SourceCardId, entry.SourceCardId, StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }

                var sign = next.EntryType == BattleCombatLogEntryType.ResourceSpent ? "-" : "+";
                row.ExtraBadgeSegments.Add(new CombatLogBadgeSegment(
                    ResolveResourceIcon(next.ResourceType),
                    $"{sign}{Math.Max(0, next.Amount)}",
                    ResolveResourceColor(next.ResourceType)));
                previousStructured = next;
                index++;
            }

            if (index + 1 >= entries.Count) return;
            var follow = entries[index + 1];
            if (follow == null ||
                follow.SourceOwnerId != entry.SourceOwnerId ||
                !string.Equals(follow.SourceCardId, entry.SourceCardId, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var coloredSource = ColorizeName(ResolveCardName(entry.SourceCardId, cardNameResolver), entry.SourceOwnerId);
            if (follow.EntryType == BattleCombatLogEntryType.Healing)
            {
                // R-320: "R-320 → {기계 유닛} [액티브 +회복]" (free active since 2026-12-06)
                var coloredTarget = ColorizeName(ResolveCardName(follow.TargetCardId, cardNameResolver), follow.TargetOwnerId);
                var healed = ComputeHealDelta(follow.TargetHpHistory, follow.Amount);
                row.PrimaryText = $"{coloredSource} → {coloredTarget}";
                row.ExtraBadgeSegments.Add(new CombatLogBadgeSegment(
                    CombatLogRowIcon.Heal,
                    healed > 0 ? $"+{healed}" : After333Localization.T("battle.row_heal"),
                    HealBadgeColor));
                if (follow.HasHoldPreview)
                {
                    row.SourceIndex = index + 1;
                    row.HasHoldPreview = true;
                }

                previousStructured = follow;
                index++;
            }
            else if (follow.EntryType == BattleCombatLogEntryType.CardGenerated)
            {
                // 기가 팩토리: "기가 팩토리 → {기계 카드 / 카드} [액티브 획득]" (free active since 2026-12-07)
                var targetText = string.IsNullOrWhiteSpace(follow.TargetCardId)
                    ? After333Localization.T("battle.card_generic")
                    : ColorizeName(ResolveCardName(follow.TargetCardId, cardNameResolver), follow.TargetOwnerId);
                row.PrimaryText = $"{coloredSource} → {targetText}";
                row.ExtraBadgeSegments.Add(new CombatLogBadgeSegment(
                    CombatLogRowIcon.Draw,
                    After333Localization.T("battle.row_gained"),
                    MagicBadgeColor));
                if (follow.HasHoldPreview)
                {
                    row.SourceIndex = index + 1;
                    row.HasHoldPreview = true;
                }

                previousStructured = follow;
                index++;
            }
        }

        private static void MergeSummonStatusFollowUps(
            CombatLogCompactRowModel row,
            BattleCombatLogEntryDto entry,
            IReadOnlyList<BattleCombatLogEntryDto> entries,
            ref int index,
            ref BattleCombatLogEntryDto previousStructured)
        {
            while (index + 1 < entries.Count)
            {
                var next = entries[index + 1];
                if (next == null ||
                    (next.EntryType != BattleCombatLogEntryType.HidingApplied &&
                     next.EntryType != BattleCombatLogEntryType.SealboundApplied) ||
                    next.TargetOwnerId != entry.SourceOwnerId ||
                    !string.Equals(next.TargetCardId, entry.SourceCardId, StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }

                var label = next.EntryType == BattleCombatLogEntryType.HidingApplied
                    ? After333Localization.T("battle.row_stealth")
                    : After333Localization.Tf("battle.row_sealed", Math.Max(1, next.Amount));
                if (string.IsNullOrEmpty(row.BadgeText))
                {
                    row.BadgeText = label;
                    row.BadgeColor = StatusBadgeColor;
                }
                else
                {
                    row.ExtraBadgeSegments.Add(new CombatLogBadgeSegment(CombatLogRowIcon.None, label, StatusBadgeColor));
                }

                previousStructured = next;
                index++;
            }
        }

        private static CombatLogCompactRowModel MergeSingleTargetSpellFollowUps(
            CombatLogCompactRowModel row,
            BattleCombatLogEntryDto entry,
            IReadOnlyList<BattleCombatLogEntryDto> entries,
            ref int index,
            ref BattleCombatLogEntryDto previousStructured,
            Func<string, string> cardNameResolver,
            Func<string, bool> isPowerUpkeepCard)
        {
            if (AreaOrMultiTargetSpellCardIds.Contains(entry.SourceCardId ?? string.Empty))
            {
                return row;
            }

            // 1) Resource spells (e.g. 마정석): "마정석 [마법 💎+1]"
            var mergedResource = false;
            while (index + 1 < entries.Count)
            {
                var next = entries[index + 1];
                if (next == null ||
                    (next.EntryType != BattleCombatLogEntryType.ResourceGained &&
                     next.EntryType != BattleCombatLogEntryType.ResourceSpent) ||
                    next.SourceOwnerId != entry.SourceOwnerId ||
                    !string.Equals(next.SourceCardId, entry.SourceCardId, StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }

                var sign = next.EntryType == BattleCombatLogEntryType.ResourceSpent ? "-" : "+";
                row.ExtraBadgeSegments.Add(new CombatLogBadgeSegment(
                    ResolveResourceIcon(next.ResourceType),
                    $"{sign}{Math.Max(0, next.Amount)}",
                    ResolveResourceColor(next.ResourceType)));
                previousStructured = next;
                index++;
                mergedResource = true;
            }

            if (mergedResource || index + 1 >= entries.Count) return row;

            var follow = entries[index + 1];
            if (follow == null) return row;

            var sameSpell = follow.SourceOwnerId == entry.SourceOwnerId &&
                            string.Equals(follow.SourceCardId, entry.SourceCardId, StringComparison.OrdinalIgnoreCase);

            // 2) Draw spells (e.g. 욕망의 항아리): "욕망의 항아리 [마법 드로우 +2]"
            if (sameSpell && follow.EntryType == BattleCombatLogEntryType.CardDrawn)
            {
                row.ExtraBadgeSegments.Add(new CombatLogBadgeSegment(
                    CombatLogRowIcon.Draw,
                    After333Localization.Tf("battle.row_draw_badge", Math.Max(1, follow.Amount)),
                    MagicBadgeColor));
                if (follow.HasHoldPreview)
                {
                    row.SourceIndex = index + 1;
                    row.HasHoldPreview = true;
                }

                previousStructured = follow;
                index++;
                return row;
            }

            // 3) Single-target Damage / Healing / AttackBuff / DestructionMark
            if (sameSpell &&
                (follow.EntryType == BattleCombatLogEntryType.Damage ||
                 follow.EntryType == BattleCombatLogEntryType.Healing ||
                 follow.EntryType == BattleCombatLogEntryType.AttackBuffApplied ||
                 follow.EntryType == BattleCombatLogEntryType.DestructionMarked))
            {
                var hasSecondSameOutcome = index + 2 < entries.Count &&
                    entries[index + 2] != null &&
                    entries[index + 2].EntryType == follow.EntryType &&
                    entries[index + 2].SourceOwnerId == entry.SourceOwnerId &&
                    string.Equals(entries[index + 2].SourceCardId, entry.SourceCardId, StringComparison.OrdinalIgnoreCase);
                if (!hasSecondSameOutcome)
                {
                    var merged = BuildRow(follow, entry, string.Empty, index + 1, cardNameResolver, isPowerUpkeepCard);
                    if (merged != null)
                    {
                        merged.Icon = CombatLogRowIcon.Spell;
                        merged.Owner = ToRowOwner(entry.SourceOwnerId);
                        if (!merged.HasHoldPreview && row.HasHoldPreview)
                        {
                            merged.SourceIndex = row.SourceIndex;
                            merged.HasHoldPreview = true;
                        }

                        previousStructured = follow;
                        index++;
                        return merged;
                    }
                }
            }

            // 4) Single-target status spells (e.g. 점혈, 환술, 망각)
            if (IsSingleStatusAppliedType(follow.EntryType))
            {
                var hasSecondStatus = index + 2 < entries.Count &&
                    entries[index + 2] != null &&
                    IsSingleStatusAppliedType(entries[index + 2].EntryType);
                if (!hasSecondStatus)
                {
                    var statusRow = BuildRow(follow, entry, string.Empty, index + 1, cardNameResolver, isPowerUpkeepCard);
                    if (statusRow != null)
                    {
                        var coloredSource = ColorizeName(ResolveCardName(entry.SourceCardId, cardNameResolver), entry.SourceOwnerId);
                        var coloredTarget = ColorizeName(ResolveCardName(follow.TargetCardId, cardNameResolver), follow.TargetOwnerId);
                        row.PrimaryText = $"{coloredSource} → {coloredTarget}";
                        row.BadgeText = statusRow.BadgeText;
                        row.BadgeColor = statusRow.BadgeColor;
                        if (!row.HasHoldPreview && statusRow.HasHoldPreview)
                        {
                            row.SourceIndex = index + 1;
                            row.HasHoldPreview = true;
                        }

                        previousStructured = follow;
                        index++;
                    }
                }
            }

            return row;
        }

        private static void MergeTrapDamageFollowUp(
            CombatLogCompactRowModel row,
            BattleCombatLogEntryDto entry,
            IReadOnlyList<BattleCombatLogEntryDto> entries,
            ref int index,
            ref BattleCombatLogEntryDto previousStructured,
            Func<string, string> cardNameResolver,
            Func<string, bool> isPowerUpkeepCard)
        {
            if (index + 1 >= entries.Count) return;
            var next = entries[index + 1];
            if (next == null ||
                next.EntryType != BattleCombatLogEntryType.Damage ||
                next.SourceOwnerId != entry.SourceOwnerId ||
                !string.Equals(next.SourceCardId, entry.SourceCardId, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var dmgRow = BuildRow(next, entry, string.Empty, index + 1, cardNameResolver, isPowerUpkeepCard);
            if (dmgRow != null && dmgRow.HasResultBadge)
            {
                row.ExtraBadgeSegments.Add(new CombatLogBadgeSegment(dmgRow.BadgeIcon, dmgRow.BadgeText, dmgRow.BadgeColor));
            }

            previousStructured = next;
            index++;
        }

        private static void MergeSplitResourceSpentFollowUps(
            CombatLogCompactRowModel row,
            BattleCombatLogEntryDto entry,
            IReadOnlyList<BattleCombatLogEntryDto> entries,
            ref int index,
            ref BattleCombatLogEntryDto previousStructured)
        {
            while (index + 1 < entries.Count)
            {
                var next = entries[index + 1];
                if (next == null ||
                    next.EntryType != BattleCombatLogEntryType.ResourceSpent ||
                    next.SourceOwnerId != entry.SourceOwnerId ||
                    !string.Equals(next.SourceCardId, entry.SourceCardId, StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }

                row.ExtraBadgeSegments.Add(new CombatLogBadgeSegment(
                    ResolveResourceIcon(next.ResourceType),
                    $"-{Math.Max(0, next.Amount)}",
                    ResolveResourceColor(next.ResourceType)));
                previousStructured = next;
                index++;
            }
        }

        private static bool IsSingleStatusAppliedType(BattleCombatLogEntryType entryType)
        {
            return entryType == BattleCombatLogEntryType.StunApplied ||
                   entryType == BattleCombatLogEntryType.FreezeApplied ||
                   entryType == BattleCombatLogEntryType.HuanShuApplied ||
                   entryType == BattleCombatLogEntryType.ErasureApplied ||
                   entryType == BattleCombatLogEntryType.DrainedApplied ||
                   entryType == BattleCombatLogEntryType.SealboundApplied;
        }

        public static CombatLogCompactRowModel BuildRow(
            BattleCombatLogEntryDto entry,
            BattleCombatLogEntryDto previousEntry,
            string fallbackLine,
            int sourceIndex,
            Func<string, string> cardNameResolver,
            Func<string, bool> isPowerUpkeepCard = null)
        {
            var row = BuildRowCore(entry, previousEntry, fallbackLine, sourceIndex, cardNameResolver, isPowerUpkeepCard);
            if (row != null && entry != null && entry.HasTriggerProgress && row.Kind == CombatLogRowKind.Normal)
            {
                var token = $"({entry.TriggerIndex}/{entry.TriggerCount})";
                if (string.IsNullOrEmpty(row.BadgeText))
                {
                    row.BadgeText = token;
                }
                else if (row.BadgeText.IndexOf(token, StringComparison.Ordinal) < 0)
                {
                    row.BadgeText = $"{row.BadgeText} {token}";
                }
            }

            return row;
        }

        private static CombatLogCompactRowModel BuildRowCore(
            BattleCombatLogEntryDto entry,
            BattleCombatLogEntryDto previousEntry,
            string fallbackLine,
            int sourceIndex,
            Func<string, string> cardNameResolver,
            Func<string, bool> isPowerUpkeepCard)
        {
            if (entry == null)
            {
                return BuildFallbackRow(fallbackLine, sourceIndex);
            }

            // User 2026-12-03: omit plain TurnEnded (merged into TurnStarted divider) and UpgradeApplied.
            if (entry.EntryType == BattleCombatLogEntryType.TurnEnded ||
                entry.EntryType == BattleCombatLogEntryType.UpgradeApplied)
            {
                return null;
            }

            // Omit redundant OccupantRemoved line when the immediately preceding attack/damage/mark already showed the kill.
            if (entry.EntryType == BattleCombatLogEntryType.OccupantRemoved &&
                IsRedundantRemovalAfter(entry, previousEntry))
            {
                return null;
            }

            var sourceName = ResolveCardName(entry.SourceCardId, cardNameResolver);
            var targetName = ResolveCardName(entry.TargetCardId, cardNameResolver);
            var coloredSource = ColorizeName(sourceName, entry.SourceOwnerId);
            var coloredTarget = ColorizeName(targetName, entry.TargetOwnerId);
            var triggerSuffix = entry.HasTriggerProgress ? $" ({entry.TriggerIndex}/{entry.TriggerCount})" : string.Empty;

            var row = new CombatLogCompactRowModel
            {
                Kind = CombatLogRowKind.Normal,
                Owner = ToRowOwner(entry.SourceOwnerId),
                Tone = CombatLogRowTone.Default,
                SourceIndex = sourceIndex,
                HasHoldPreview = entry.HasHoldPreview,
                StableKey = BuildStableKey(entry, fallbackLine),
            };

            switch (entry.EntryType)
            {
                case BattleCombatLogEntryType.BattleStarted:
                    row.Kind = CombatLogRowKind.BattleBanner;
                    row.Owner = ToRowOwner(entry.SourceOwnerId);
                    row.PrimaryText = After333Localization.T(entry.SourceOwnerId == PlayerId.Player
                        ? "battle.row_start_mine"
                        : "battle.row_start_opponent");
                    return row;

                case BattleCombatLogEntryType.TurnStarted:
                    row.Kind = CombatLogRowKind.TurnDivider;
                    row.Owner = ToRowOwner(entry.SourceOwnerId);
                    row.TurnGroupKey = $"turn:{Math.Max(1, entry.TurnNumber)}:{(int)entry.SourceOwnerId}";
                    row.PrimaryText = After333Localization.Tf(
                        entry.SourceOwnerId == PlayerId.Player ? "battle.row_turn_mine" : "battle.row_turn_opponent",
                        Math.Max(1, entry.TurnNumber));
                    return row;

                case BattleCombatLogEntryType.TurnTimedOut:
                    row.Tone = CombatLogRowTone.Subtle;
                    row.Icon = CombatLogRowIcon.Status;
                    row.PrimaryText = After333Localization.T("battle.row_timeout");
                    row.BadgeText = After333Localization.T("battle.row_timeout_badge");
                    row.BadgeColor = SubtleBadgeColor;
                    return row;

                case BattleCombatLogEntryType.BattleEnded:
                    row.Kind = CombatLogRowKind.BattleBanner;
                    row.Owner = entry.IsDraw ? CombatLogRowOwner.Neutral : ToRowOwner(entry.TargetOwnerId);
                    row.Tone = CombatLogRowTone.Highlight;
                    row.PrimaryText = After333Localization.T(entry.IsDraw
                        ? "battle.row_end_draw"
                        : (entry.TargetOwnerId == PlayerId.Player ? "battle.row_end_win" : "battle.row_end_loss"));
                    return row;

                case BattleCombatLogEntryType.UnitSummoned:
                    row.Icon = CombatLogRowIcon.Summon;
                    row.PrimaryText = After333Localization.Tf("battle.row_summoned", coloredSource);
                    return row;

                case BattleCombatLogEntryType.BuildingConstructed:
                    row.Icon = CombatLogRowIcon.Build;
                    row.PrimaryText = After333Localization.Tf("battle.row_built", coloredSource);
                    return row;

                case BattleCombatLogEntryType.OccupantMoved:
                    row.Tone = CombatLogRowTone.Subtle;
                    row.Icon = CombatLogRowIcon.Move;
                    row.PrimaryText = After333Localization.Tf("battle.row_moved", coloredSource);
                    return row;

                case BattleCombatLogEntryType.OccupantsSwapped:
                    row.Tone = CombatLogRowTone.Subtle;
                    row.Icon = CombatLogRowIcon.Move;
                    row.PrimaryText = $"{coloredSource} · {coloredTarget}";
                    row.BadgeText = After333Localization.T("battle.row_swap");
                    row.BadgeColor = SubtleBadgeColor;
                    return row;

                case BattleCombatLogEntryType.Attack:
                    BuildAttackRow(row, entry, coloredSource, coloredTarget);
                    return row;

                case BattleCombatLogEntryType.SpellCast:
                    row.Icon = CombatLogRowIcon.Spell;
                    row.PrimaryText = string.IsNullOrWhiteSpace(entry.TargetCardId)
                        ? coloredSource
                        : $"{coloredSource} → {coloredTarget}";
                    row.BadgeText = string.IsNullOrEmpty(triggerSuffix) ? After333Localization.T("battle.row_spell") : triggerSuffix.Trim();
                    row.BadgeColor = MagicBadgeColor;
                    return row;

                case BattleCombatLogEntryType.Damage:
                    BuildDamageRow(row, entry, sourceName, coloredTarget, triggerSuffix);
                    return row;

                case BattleCombatLogEntryType.Healing:
                    BuildHealingRow(row, entry, coloredTarget, triggerSuffix);
                    return row;

                case BattleCombatLogEntryType.ResourceGained:
                    row.Icon = ResolveResourceIcon(entry.ResourceType);
                    row.BadgeIcon = row.Icon;
                    row.PrimaryText = coloredSource;
                    row.BadgeText = $"+{Math.Max(0, entry.Amount)}{triggerSuffix}";
                    row.BadgeColor = ResolveResourceColor(entry.ResourceType);
                    return row;

                case BattleCombatLogEntryType.ResourceSpent:
                    row.Tone = CombatLogRowTone.Subtle;
                    var spentIcon = ResolveResourceIcon(entry.ResourceType);
                    row.Icon = isPowerUpkeepCard != null && isPowerUpkeepCard(entry.SourceCardId)
                        ? CombatLogRowIcon.ResourcePower
                        : spentIcon;
                    row.BadgeIcon = spentIcon;
                    row.PrimaryText = coloredSource;
                    row.BadgeText = $"-{Math.Max(0, entry.Amount)}{triggerSuffix}";
                    row.BadgeColor = ResolveResourceColor(entry.ResourceType);
                    return row;

                case BattleCombatLogEntryType.TrapInstalled:
                    row.Icon = CombatLogRowIcon.Trap;
                    row.PrimaryText = entry.SourceOwnerId == PlayerId.Player && !string.IsNullOrWhiteSpace(entry.SourceCardId)
                        ? (After333Localization.IsEnglish ? $"{coloredSource} Armed" : $"{coloredSource} 설치")
                        : (After333Localization.IsEnglish ? "Trap Armed" : "트랩 설치");
                    row.BadgeText = After333Localization.IsEnglish ? "Trap" : "트랩";
                    row.BadgeColor = GoldColor;
                    return row;

                case BattleCombatLogEntryType.TrapTriggered:
                    row.Tone = CombatLogRowTone.Highlight;
                    row.Icon = CombatLogRowIcon.Trap;
                    row.PrimaryText = $"{coloredSource} → {coloredTarget}";
                    row.BadgeText = ResolveTrapShortResult(entry.SourceCardId);
                    row.BadgeColor = PhysicalBadgeColor;
                    return row;

                case BattleCombatLogEntryType.ActiveEffectActivated:
                    row.Icon = CombatLogRowIcon.Spell;
                    row.PrimaryText = coloredSource;
                    row.BadgeText = After333Localization.IsEnglish ? "Active" : "액티브";
                    row.BadgeColor = MagicBadgeColor;
                    return row;

                case BattleCombatLogEntryType.ShielderRedirected:
                    row.Icon = CombatLogRowIcon.Shield;
                    row.PrimaryText = After333Localization.Tf("battle.row_protected", coloredSource, coloredTarget);
                    ApplyTargetOutcomeBadge(row, entry.SourceHpHistory, entry.SourceRemoved, entry.SourceDamagePrevented, DamageType.Physical, 0, string.Empty);
                    return row;

                case BattleCombatLogEntryType.EndureTriggered:
                    row.Owner = ToRowOwner(entry.TargetOwnerId);
                    row.Tone = CombatLogRowTone.Highlight;
                    row.Icon = CombatLogRowIcon.Shield;
                    row.PrimaryText = coloredTarget;
                    row.BadgeText = After333Localization.T("battle.keyword_endure");
                    row.BadgeColor = DefenseBadgeColor;
                    return row;

                case BattleCombatLogEntryType.TimedBombCountdown:
                    row.Tone = CombatLogRowTone.Subtle;
                    row.Icon = CombatLogRowIcon.Status;
                    row.PrimaryText = After333Localization.Tf("battle.row_countdown", coloredSource);
                    row.BadgeText = string.IsNullOrEmpty(triggerSuffix) ? After333Localization.T("battle.row_waiting") : triggerSuffix.Trim();
                    row.BadgeColor = SubtleBadgeColor;
                    return row;

                case BattleCombatLogEntryType.PersistentEffectTriggered:
                    var isClosedDoor = string.Equals(entry.SourceCardId, ClosedDoorTrainingRules.CardId, StringComparison.OrdinalIgnoreCase);
                    row.Tone = CombatLogRowTone.Subtle;
                    row.Icon = isClosedDoor ? CombatLogRowIcon.Status : CombatLogRowIcon.Spell;
                    row.PrimaryText = After333Localization.Tf("battle.row_triggered", coloredSource);
                    row.BadgeText = string.IsNullOrEmpty(triggerSuffix) ? After333Localization.T("battle.row_trigger_badge") : triggerSuffix.Trim();
                    row.BadgeColor = isClosedDoor ? StatusBadgeColor : MagicBadgeColor;
                    return row;

                case BattleCombatLogEntryType.AttackBuffApplied:
                    row.Owner = ToRowOwner(entry.TargetOwnerId);
                    row.Icon = CombatLogRowIcon.Buff;
                    row.PrimaryText = string.IsNullOrWhiteSpace(entry.SourceCardId) ? coloredTarget : $"{coloredSource} → {coloredTarget}";
                    row.BadgeText = $"ATK +{Math.Max(0, entry.AttackBonus)}";
                    row.BadgeColor = HealBadgeColor;
                    return row;

                case BattleCombatLogEntryType.WeaponEquipped:
                    row.Owner = ToRowOwner(entry.TargetOwnerId);
                    row.Icon = CombatLogRowIcon.Buff;
                    row.PrimaryText = $"{coloredSource} → {coloredTarget}";
                    row.BadgeText = $"ATK +{Math.Max(0, entry.AttackBonus)} ({Math.Max(0, entry.Amount)})";
                    row.BadgeColor = GoldColor;
                    return row;

                case BattleCombatLogEntryType.WeaponBroken:
                    row.Owner = ToRowOwner(entry.TargetOwnerId);
                    row.Icon = CombatLogRowIcon.Skull;
                    row.PrimaryText = coloredSource;
                    row.BadgeText = After333Localization.T("battle.row_weapon_broken");
                    row.BadgeColor = KillBadgeColor;
                    return row;

                case BattleCombatLogEntryType.HeroGrowth:
                    row.Owner = ToRowOwner(entry.TargetOwnerId);
                    row.Icon = CombatLogRowIcon.Buff;
                    row.PrimaryText = coloredTarget;
                    row.BadgeText = entry.AttackBonus > 0 ? $"ATK +{entry.AttackBonus}" : $"HP +{Math.Max(0, entry.HpBonus)}";
                    row.BadgeColor = HealBadgeColor;
                    return row;

                case BattleCombatLogEntryType.HandFullDiscarded:
                    row.Owner = ToRowOwner(entry.SourceOwnerId);
                    row.Icon = CombatLogRowIcon.Draw;
                    row.PrimaryText = coloredSource;
                    row.BadgeText = After333Localization.T("battle.row_discarded");
                    row.BadgeColor = KillBadgeColor;
                    return row;

                case BattleCombatLogEntryType.CardDrawn:
                    row.Icon = CombatLogRowIcon.Draw;
                    row.PrimaryText = coloredSource;
                    row.BadgeText = After333Localization.Tf("battle.row_draw_badge", Math.Max(1, entry.Amount));
                    row.BadgeColor = MagicBadgeColor;
                    return row;

                case BattleCombatLogEntryType.CardGenerated:
                    row.Icon = CombatLogRowIcon.Draw;
                    row.PrimaryText = string.IsNullOrWhiteSpace(entry.TargetCardId)
                        ? $"{coloredSource} → {After333Localization.T("battle.card_generic")}"
                        : $"{coloredSource} → {coloredTarget}";
                    row.BadgeText = After333Localization.T("battle.row_gained");
                    row.BadgeColor = MagicBadgeColor;
                    return row;

                case BattleCombatLogEntryType.DestructionMarked:
                    row.Icon = CombatLogRowIcon.Skull;
                    row.PrimaryText = $"{coloredSource} → {coloredTarget}";
                    row.BadgeText = After333Localization.T("battle.row_destroy_mark");
                    row.BadgeColor = KillBadgeColor;
                    return row;

                case BattleCombatLogEntryType.DestroyedByMark:
                    row.Tone = CombatLogRowTone.Highlight;
                    row.Icon = CombatLogRowIcon.Skull;
                    row.PrimaryText = $"{coloredSource} → {coloredTarget}";
                    row.BadgeUsesSkullIcon = true;
                    row.BadgeColor = KillBadgeColor;
                    return row;

                case BattleCombatLogEntryType.OccupantRemoved:
                    row.Owner = ToRowOwner(entry.TargetOwnerId);
                    row.Tone = CombatLogRowTone.Highlight;
                    row.Icon = CombatLogRowIcon.Skull;
                    row.PrimaryText = After333Localization.Tf("battle.row_defeated", coloredTarget);
                    row.BadgeUsesSkullIcon = true;
                    row.BadgeColor = KillBadgeColor;
                    return row;

                case BattleCombatLogEntryType.DrainedApplied:
                    return BuildStatusRow(row, entry.TargetOwnerId, coloredTarget, After333Localization.IsEnglish ? "Drained" : "방전", false);
                case BattleCombatLogEntryType.DrainedCleared:
                    return BuildStatusRow(row, entry.TargetOwnerId, coloredTarget, After333Localization.IsEnglish ? "Drained Cleared" : "방전 해제", true);
                case BattleCombatLogEntryType.StunApplied:
                    return BuildStatusRow(row, entry.TargetOwnerId, coloredTarget, After333Localization.IsEnglish ? "Stun" : "스턴", false);
                case BattleCombatLogEntryType.StunCleared:
                    return BuildStatusRow(row, entry.TargetOwnerId, coloredTarget, After333Localization.IsEnglish ? "Stun Cleared" : "스턴 해제", true);
                case BattleCombatLogEntryType.FreezeApplied:
                    return BuildStatusRow(row, entry.TargetOwnerId, coloredTarget, After333Localization.IsEnglish ? "Frozen" : "빙결", false);
                case BattleCombatLogEntryType.FreezeCleared:
                    return BuildStatusRow(row, entry.TargetOwnerId, coloredTarget, After333Localization.IsEnglish ? "Frozen Cleared" : "빙결 해제", true);
                case BattleCombatLogEntryType.ErasureApplied:
                    return BuildStatusRow(row, entry.TargetOwnerId, coloredTarget, After333Localization.IsEnglish ? "Silence" : "침묵", false);
                case BattleCombatLogEntryType.ErasureCleared:
                    return BuildStatusRow(row, entry.TargetOwnerId, coloredTarget, After333Localization.IsEnglish ? "Silence Cleared" : "침묵 해제", true);
                case BattleCombatLogEntryType.HidingApplied:
                    return BuildStatusRow(row, entry.TargetOwnerId, coloredTarget, After333Localization.IsEnglish ? "Stealth" : "은신", false);
                case BattleCombatLogEntryType.HidingRevealed:
                    return BuildStatusRow(row, entry.TargetOwnerId, coloredTarget, After333Localization.IsEnglish ? "Stealth Revealed" : "은신 해제", true);
                case BattleCombatLogEntryType.HuanShuApplied:
                    return BuildStatusRow(row, entry.TargetOwnerId, coloredTarget, After333Localization.IsEnglish ? "Huan Shu" : "환술", false);
                case BattleCombatLogEntryType.HuanShuCleared:
                    return BuildStatusRow(row, entry.TargetOwnerId, coloredTarget, After333Localization.IsEnglish ? "Huan Shu Cleared" : "환술 해제", true);
                case BattleCombatLogEntryType.SealboundApplied:
                    return BuildStatusRow(row, entry.TargetOwnerId, coloredTarget, After333Localization.IsEnglish ? $"Sealed {Math.Max(1, entry.Amount)}T" : $"봉인 {Math.Max(1, entry.Amount)}턴", false);
                case BattleCombatLogEntryType.SealboundReleased:
                    return BuildStatusRow(row, entry.TargetOwnerId, coloredTarget, After333Localization.IsEnglish ? "Seal Released" : "봉인 해제", true);

                case BattleCombatLogEntryType.DemonKingRevivalStarted:
                    return BuildStatusRow(row, entry.TargetOwnerId, coloredTarget, After333Localization.IsEnglish ? $"Sealed {Math.Max(1, entry.Amount)}T" : $"봉인 {Math.Max(1, entry.Amount)}턴", false);

                case BattleCombatLogEntryType.DemonKingRevived:
                    row.Owner = ToRowOwner(entry.TargetOwnerId);
                    row.Tone = CombatLogRowTone.Highlight;
                    row.Icon = CombatLogRowIcon.Buff;
                    row.PrimaryText = After333Localization.IsEnglish ? $"{coloredTarget} Revived" : $"{coloredTarget} 부활";
                    row.BadgeText = $"+{Math.Max(0, entry.AttackBonus)}";
                    row.BadgeColor = GoldColor;
                    return row;

                case BattleCombatLogEntryType.OccupantControlled:
                    row.Tone = CombatLogRowTone.Highlight;
                    row.Icon = CombatLogRowIcon.Status;
                    row.PrimaryText = $"{After333Localization.ResolveUiCardName("Gu", "고독")} → {coloredSource}";
                    row.BadgeText = After333Localization.IsEnglish ? "Control" : "복종";
                    row.BadgeColor = StatusBadgeColor;
                    return row;

                case BattleCombatLogEntryType.HuanShuRedirected:
                    row.Icon = CombatLogRowIcon.Status;
                    row.PrimaryText = $"{coloredSource} → {coloredTarget}";
                    row.BadgeText = After333Localization.IsEnglish ? "Huan Shu" : "환술";
                    row.BadgeColor = StatusBadgeColor;
                    return row;

                default:
                    return BuildFallbackRow(fallbackLine, sourceIndex);
            }
        }

        private static void BuildAttackRow(
            CombatLogCompactRowModel row,
            BattleCombatLogEntryDto entry,
            string coloredSource,
            string coloredTarget)
        {
            row.Icon = CombatLogRowIcon.Attack;
            row.Tone = entry.TargetRemoved || entry.SourceRemoved ? CombatLogRowTone.Highlight : CombatLogRowTone.Default;
            row.PrimaryText = coloredSource;
            row.SecondaryText = $"→ {coloredTarget}";

            if (entry.HasCounterattack)
            {
                var counterDamage = ComputeDamageDelta(entry.SourceHpHistory, entry.SourcePreview);
                var sourceDied = entry.SourceRemoved ||
                    (entry.SourceHpHistory != null && entry.SourceHpHistory.Count > 0 && entry.SourceHpHistory[entry.SourceHpHistory.Count - 1] <= 0);
                if (sourceDied)
                {
                    row.SourceBadgeUsesSkullIcon = true;
                    row.SourceBadgeColor = KillBadgeColor;
                }
                else if (entry.SourceDamagePrevented)
                {
                    row.SourceBadgeText = After333Localization.T("battle.row_blocked");
                    row.SourceBadgeColor = DefenseBadgeColor;
                }
                else
                {
                    row.SourceBadgeText = counterDamage > 0 ? $"-{counterDamage}" : "0";
                    row.SourceBadgeColor = counterDamage > 0 ? PhysicalBadgeColor : SubtleBadgeColor;
                }
            }

            var targetDamage = ComputeDamageDelta(entry.TargetHpHistory, entry.TargetPreview);
            ApplyTargetOutcomeBadge(row, entry.TargetHpHistory, entry.TargetRemoved, entry.TargetDamagePrevented, entry.DamageType, targetDamage, string.Empty,
                entry.TargetInvinciblePrevented);
        }

        private static void BuildDamageRow(
            CombatLogCompactRowModel row,
            BattleCombatLogEntryDto entry,
            string sourceName,
            string coloredTarget,
            string triggerSuffix)
        {
            row.Icon = CombatLogRowIcon.Damage;
            row.Tone = entry.TargetRemoved ? CombatLogRowTone.Highlight : CombatLogRowTone.Default;
            var cause = ResolveShortDamageCause(entry.ValueCause, sourceName);
            var coloredCause = entry.ValueCause == BattleValueChangeCause.Fallout || entry.ValueCause == BattleValueChangeCause.DeckExhaustion
                ? $"<color={MutedColorHex}>{cause}</color>"
                : ColorizeName(cause, entry.SourceOwnerId);
            row.PrimaryText = $"{coloredCause} → {coloredTarget}";
            var amount = entry.Amount > 0 ? entry.Amount : ComputeDamageDelta(entry.TargetHpHistory, entry.TargetPreview);
            ApplyTargetOutcomeBadge(row, entry.TargetHpHistory, entry.TargetRemoved, entry.TargetDamagePrevented, entry.DamageType, amount, triggerSuffix,
                entry.TargetInvinciblePrevented);
        }

        private static void BuildHealingRow(
            CombatLogCompactRowModel row,
            BattleCombatLogEntryDto entry,
            string coloredTarget,
            string triggerSuffix)
        {
            row.Owner = ToRowOwner(entry.TargetOwnerId);
            row.Icon = CombatLogRowIcon.Heal;
            var cause = ResolveShortHealCause(entry.ValueCause, entry.SourceCardId);
            row.PrimaryText = $"{ColorizeName(cause, entry.TargetOwnerId)} → {coloredTarget}";
            var healed = ComputeHealDelta(entry.TargetHpHistory, entry.Amount);
            row.BadgeText = (healed > 0 ? $"+{healed}" : After333Localization.T("battle.row_heal")) + triggerSuffix;
            row.BadgeColor = HealBadgeColor;
        }

        private static CombatLogCompactRowModel BuildStatusRow(
            CombatLogCompactRowModel row,
            PlayerId targetOwnerId,
            string coloredTarget,
            string statusLabel,
            bool cleared)
        {
            row.Owner = ToRowOwner(targetOwnerId);
            row.Tone = cleared ? CombatLogRowTone.Subtle : CombatLogRowTone.Default;
            row.Icon = CombatLogRowIcon.Status;
            row.PrimaryText = coloredTarget;
            row.BadgeText = statusLabel;
            row.BadgeColor = cleared ? SubtleBadgeColor : StatusBadgeColor;
            return row;
        }

        private static void ApplyTargetOutcomeBadge(
            CombatLogCompactRowModel row,
            IReadOnlyList<int> hpHistory,
            bool removed,
            bool prevented,
            DamageType damageType,
            int knownDamage,
            string triggerSuffix,
            bool invinciblePrevented = false)
        {
            var died = removed || (hpHistory != null && hpHistory.Count > 0 && hpHistory[hpHistory.Count - 1] <= 0);
            if (died)
            {
                row.BadgeUsesSkullIcon = true;
                row.BadgeText = triggerSuffix.Trim();
                row.BadgeColor = KillBadgeColor;
                return;
            }

            if (prevented)
            {
                // User decision 2026-12-08: an Invincible stop shows "무적" (like its popup); others keep "방어".
                row.BadgeText = After333Localization.T(invinciblePrevented ? "battle.keyword_invincible" : "battle.row_blocked") + triggerSuffix;
                row.BadgeColor = DefenseBadgeColor;
                return;
            }

            var dmg = knownDamage > 0 ? knownDamage : ComputeDamageDelta(hpHistory, null);
            row.BadgeText = dmg > 0 ? $"-{dmg}{triggerSuffix}" : $"0{triggerSuffix}";
            row.BadgeColor = ResolveDamageColor(damageType);
        }

        private static CombatLogCompactRowModel BuildFallbackRow(string fallbackLine, int sourceIndex)
        {
            if (string.IsNullOrWhiteSpace(fallbackLine)) return null;
            var trimmed = fallbackLine.Trim();
            if (After333Localization.IsStockText(trimmed, "battle.log_empty")) return null;
            var owner = trimmed.StartsWith(After333Localization.T("battle.owner_player"), StringComparison.Ordinal)
                ? CombatLogRowOwner.Player
                : (trimmed.StartsWith(After333Localization.T("battle.owner_opponent"), StringComparison.Ordinal) ? CombatLogRowOwner.Opponent : CombatLogRowOwner.Neutral);
            return new CombatLogCompactRowModel
            {
                Kind = CombatLogRowKind.Normal,
                Owner = owner,
                Tone = CombatLogRowTone.Default,
                Icon = CombatLogRowIcon.None,
                PrimaryText = trimmed,
                SourceIndex = sourceIndex,
                StableKey = "raw:" + trimmed,
            };
        }

        private static bool IsRedundantRemovalAfter(BattleCombatLogEntryDto removal, BattleCombatLogEntryDto previous)
        {
            if (previous == null) return false;
            var previousKilledTarget = previous.TargetRemoved &&
                previous.TargetOwnerId == removal.TargetOwnerId &&
                string.Equals(previous.TargetCardId, removal.TargetCardId, StringComparison.OrdinalIgnoreCase);
            var previousKilledSource = previous.SourceRemoved &&
                previous.SourceOwnerId == removal.TargetOwnerId &&
                string.Equals(previous.SourceCardId, removal.TargetCardId, StringComparison.OrdinalIgnoreCase);
            return (previous.EntryType == BattleCombatLogEntryType.Attack ||
                    previous.EntryType == BattleCombatLogEntryType.Damage ||
                    previous.EntryType == BattleCombatLogEntryType.DestroyedByMark) &&
                   (previousKilledTarget || previousKilledSource);
        }

        private static int ComputeDamageDelta(IReadOnlyList<int> hpHistory, BattleCombatLogCardSnapshotDto preview)
        {
            if (preview != null && preview.DamageTaken > 0) return preview.DamageTaken;
            if (hpHistory == null || hpHistory.Count < 2) return 0;
            return Math.Max(0, hpHistory[0] - Math.Max(0, hpHistory[hpHistory.Count - 1]));
        }

        private static int ComputeHealDelta(IReadOnlyList<int> hpHistory, int amount)
        {
            if (amount > 0) return amount;
            if (hpHistory == null || hpHistory.Count < 2) return 0;
            return Math.Max(0, hpHistory[hpHistory.Count - 1] - hpHistory[0]);
        }

        private static string ResolveShortDamageCause(BattleValueChangeCause cause, string sourceName)
        {
            var isEn = After333Localization.IsEnglish;
            return cause switch
            {
                BattleValueChangeCause.RedDragon => isEn ? "Red Dragon" : "레드 드래곤",
                BattleValueChangeCause.Firewall => isEn ? "Firewall" : "파이어월",
                BattleValueChangeCause.Piercing => isEn ? "Piercing" : "관통",
                BattleValueChangeCause.NuclearPowerPlant => isEn ? "Nuclear Power Plant" : "원자력 발전소",
                BattleValueChangeCause.Fallout => isEn ? "Fallout" : "낙진",
                BattleValueChangeCause.BiochemicalBomb => isEn ? "Biochemical Bomb" : "생화학폭탄",
                BattleValueChangeCause.DeckExhaustion => isEn ? "Deck Empty" : "덱 고갈",
                BattleValueChangeCause.Deploy => string.IsNullOrWhiteSpace(sourceName)
                    ? (isEn ? "Deploy" : "출정")
                    : (isEn ? $"{sourceName} (Deploy)" : $"{sourceName} (출정)"),
                BattleValueChangeCause.Spell => sourceName,
                _ => string.IsNullOrWhiteSpace(sourceName) ? (isEn ? "Effect" : "효과") : sourceName
            };
        }

        private static string ResolveShortHealCause(BattleValueChangeCause cause, string sourceCardId)
        {
            var isEn = After333Localization.IsEnglish;
            return cause switch
            {
                BattleValueChangeCause.LifeSteal => isEn ? "Lifesteal" : "흡혈",
                BattleValueChangeCause.BlueDragon => isEn ? "Blue Dragon" : "블루 드래곤",
                BattleValueChangeCause.GreenDragon => isEn ? "Green Dragon" : "청룡",
                BattleValueChangeCause.Spell when string.Equals(sourceCardId, NanoMachineRules.CardId, StringComparison.OrdinalIgnoreCase) => isEn ? "Nano Machine" : "나노머신",
                BattleValueChangeCause.Spell when string.Equals(sourceCardId, HPPotionRules.CardId, StringComparison.OrdinalIgnoreCase) => isEn ? "HP Potion" : "체력 포션",
                BattleValueChangeCause.Spell when string.Equals(sourceCardId, FastingPillRules.CardId, StringComparison.OrdinalIgnoreCase) => isEn ? "Fasting Pill" : "벽곡단",
                BattleValueChangeCause.Spell when string.Equals(sourceCardId, R320Rules.CardId, StringComparison.OrdinalIgnoreCase) => "R-320",
                _ => isEn ? "Heal" : "회복"
            };
        }

        private static string ResolveTrapShortResult(string cardId)
        {
            var isEn = After333Localization.IsEnglish;
            if (cardId == TrapMirrorFieldCardRules.CardId) return isEn ? "Reflect" : "반사";
            if (cardId == ReboundingQiCardRules.CardId) return isEn ? "Counter" : "반격 피해";
            if (cardId == IllusionArrayCardRules.CardId) return isEn ? "Redirect" : "대상 변경";
            if (cardId == ExplosiveReactiveArmourCardRules.CardId || cardId == IronDomeCardRules.CardId) return isEn ? "Destroy" : "파괴";
            if (cardId == SummonTrapCardRules.CardId) return isEn ? "Damage" : "피해";
            return isEn ? "Return" : "반환";
        }

        private static CombatLogRowIcon ResolveResourceIcon(BattleCombatLogResourceType resourceType)
        {
            return resourceType switch
            {
                BattleCombatLogResourceType.Mana => CombatLogRowIcon.ResourceMana,
                BattleCombatLogResourceType.Qi => CombatLogRowIcon.ResourceQi,
                BattleCombatLogResourceType.Power => CombatLogRowIcon.ResourcePower,
                BattleCombatLogResourceType.Gold => CombatLogRowIcon.ResourceGold,
                _ => CombatLogRowIcon.Buff
            };
        }

        private static Color ResolveResourceColor(BattleCombatLogResourceType resourceType)
        {
            return resourceType switch
            {
                BattleCombatLogResourceType.Mana => ManaColor,
                BattleCombatLogResourceType.Qi => QiColor,
                BattleCombatLogResourceType.Power => PowerColor,
                BattleCombatLogResourceType.Gold => GoldColor,
                _ => FixedBadgeColor
            };
        }

        private static Color ResolveDamageColor(DamageType damageType)
        {
            return damageType switch
            {
                DamageType.Physical => PhysicalBadgeColor,
                DamageType.Magic => MagicBadgeColor,
                DamageType.Fixed => FixedBadgeColor,
                _ => PhysicalBadgeColor
            };
        }

        private static CombatLogRowOwner ToRowOwner(PlayerId ownerId) =>
            ownerId == PlayerId.Player ? CombatLogRowOwner.Player : CombatLogRowOwner.Opponent;

        private static string ColorizeName(string displayName, PlayerId ownerId)
        {
            var hex = ownerId == PlayerId.Player ? PlayerNameColorHex : OpponentNameColorHex;
            return $"<color={hex}>{displayName}</color>";
        }

        private static string ResolveCardName(string cardId, Func<string, string> resolver)
        {
            if (string.IsNullOrWhiteSpace(cardId)) return After333Localization.IsEnglish ? "Card" : "카드";
            if (string.Equals(cardId, "Master", StringComparison.OrdinalIgnoreCase)) return After333Localization.IsEnglish ? "Master" : "마스터";
            var resolved = resolver?.Invoke(cardId);
            return After333Localization.ResolveUiCardName(cardId, string.IsNullOrWhiteSpace(resolved) ? null : resolved);
        }

        private static string BuildStableKey(BattleCombatLogEntryDto entry, string fallbackLine)
        {
            if (entry.Sequence > 0) return "seq:" + entry.Sequence;
            return $"{(int)entry.EntryType}:{entry.TurnNumber}:{(int)entry.SourceOwnerId}:{entry.SourceCardId}:{(int)entry.TargetOwnerId}:{entry.TargetCardId}:{entry.Amount}:{entry.TriggerIndex}:{fallbackLine}";
        }
    }

    /// <summary>
    /// Turn-segment incremental builder for <see cref="CombatLogCompactRowModel"/>.
    /// Partitions entries strictly along TurnStarted / BattleStarted / BattleEnded boundaries
    /// (which never merge or group across boundaries) and reuses unchanged historical segments
    /// across appends, leading trims, and turn-collapse toggles while producing identical models.
    /// </summary>
    public sealed class CombatLogCompactRowIncrementalBuilder
    {
        private readonly struct EntryFingerprint : IEquatable<EntryFingerprint>
        {
            public readonly BattleCombatLogEntryDto Reference;
            public readonly long Sequence;
            public readonly BattleCombatLogEntryType EntryType;
            public readonly int TurnNumber;
            public readonly PlayerId SourceOwnerId;
            public readonly PlayerId TargetOwnerId;
            public readonly string SourceCardId;
            public readonly string TargetCardId;
            public readonly int Amount;
            public readonly int TriggerIndex;
            public readonly int TriggerCount;
            public readonly bool SourceRemoved;
            public readonly bool TargetRemoved;
            public readonly bool TargetDamagePrevented;
            public readonly bool IsDraw;
            public readonly bool HasCounterattack;
            public readonly BattleValueChangeCause ValueCause;
            public readonly int SourceHpCount;
            public readonly int TargetHpCount;
            public readonly int SourceHpLast;
            public readonly int TargetHpLast;
            public readonly int SourcePreviewHp;
            public readonly int TargetPreviewHp;
            public readonly int TargetPreviewsCount;
            public readonly string FallbackLine;

            public EntryFingerprint(BattleCombatLogEntryDto entry, string fallbackLine)
            {
                Reference = entry;
                FallbackLine = fallbackLine ?? string.Empty;
                if (entry == null)
                {
                    Sequence = 0;
                    EntryType = default;
                    TurnNumber = 0;
                    SourceOwnerId = default;
                    TargetOwnerId = default;
                    SourceCardId = string.Empty;
                    TargetCardId = string.Empty;
                    Amount = 0;
                    TriggerIndex = 0;
                    TriggerCount = 0;
                    SourceRemoved = false;
                    TargetRemoved = false;
                    TargetDamagePrevented = false;
                    IsDraw = false;
                    HasCounterattack = false;
                    ValueCause = default;
                    SourceHpCount = 0;
                    TargetHpCount = 0;
                    SourceHpLast = 0;
                    TargetHpLast = 0;
                    SourcePreviewHp = int.MinValue;
                    TargetPreviewHp = int.MinValue;
                    TargetPreviewsCount = 0;
                    return;
                }

                Sequence = entry.Sequence;
                EntryType = entry.EntryType;
                TurnNumber = entry.TurnNumber;
                SourceOwnerId = entry.SourceOwnerId;
                TargetOwnerId = entry.TargetOwnerId;
                SourceCardId = entry.SourceCardId ?? string.Empty;
                TargetCardId = entry.TargetCardId ?? string.Empty;
                Amount = entry.Amount;
                TriggerIndex = entry.TriggerIndex;
                TriggerCount = entry.TriggerCount;
                SourceRemoved = entry.SourceRemoved;
                TargetRemoved = entry.TargetRemoved;
                TargetDamagePrevented = entry.TargetDamagePrevented;
                IsDraw = entry.IsDraw;
                HasCounterattack = entry.HasCounterattack;
                ValueCause = entry.ValueCause;
                SourceHpCount = entry.SourceHpHistory != null ? entry.SourceHpHistory.Count : 0;
                TargetHpCount = entry.TargetHpHistory != null ? entry.TargetHpHistory.Count : 0;
                SourceHpLast = SourceHpCount > 0 ? entry.SourceHpHistory[SourceHpCount - 1] : 0;
                TargetHpLast = TargetHpCount > 0 ? entry.TargetHpHistory[TargetHpCount - 1] : 0;
                SourcePreviewHp = entry.SourcePreview != null ? entry.SourcePreview.Hp : int.MinValue;
                TargetPreviewHp = entry.TargetPreview != null ? entry.TargetPreview.Hp : int.MinValue;
                TargetPreviewsCount = entry.TargetPreviews != null ? entry.TargetPreviews.Count : 0;
            }

            public bool Matches(BattleCombatLogEntryDto entry, string fallbackLine)
            {
                if (!ReferenceEquals(Reference, entry)) return false;
                if (!string.Equals(FallbackLine, fallbackLine ?? string.Empty, StringComparison.Ordinal)) return false;
                if (entry == null) return true;

                var srcHpCount = entry.SourceHpHistory != null ? entry.SourceHpHistory.Count : 0;
                var tgtHpCount = entry.TargetHpHistory != null ? entry.TargetHpHistory.Count : 0;
                var srcHpLast = srcHpCount > 0 ? entry.SourceHpHistory[srcHpCount - 1] : 0;
                var tgtHpLast = tgtHpCount > 0 ? entry.TargetHpHistory[tgtHpCount - 1] : 0;
                var srcPrevHp = entry.SourcePreview != null ? entry.SourcePreview.Hp : int.MinValue;
                var tgtPrevHp = entry.TargetPreview != null ? entry.TargetPreview.Hp : int.MinValue;
                var tgtPrevsCount = entry.TargetPreviews != null ? entry.TargetPreviews.Count : 0;

                return Sequence == entry.Sequence &&
                       EntryType == entry.EntryType &&
                       TurnNumber == entry.TurnNumber &&
                       SourceOwnerId == entry.SourceOwnerId &&
                       TargetOwnerId == entry.TargetOwnerId &&
                       Amount == entry.Amount &&
                       TriggerIndex == entry.TriggerIndex &&
                       TriggerCount == entry.TriggerCount &&
                       SourceRemoved == entry.SourceRemoved &&
                       TargetRemoved == entry.TargetRemoved &&
                       TargetDamagePrevented == entry.TargetDamagePrevented &&
                       IsDraw == entry.IsDraw &&
                       HasCounterattack == entry.HasCounterattack &&
                       ValueCause == entry.ValueCause &&
                       SourceHpCount == srcHpCount &&
                       TargetHpCount == tgtHpCount &&
                       SourceHpLast == srcHpLast &&
                       TargetHpLast == tgtHpLast &&
                       SourcePreviewHp == srcPrevHp &&
                       TargetPreviewHp == tgtPrevHp &&
                       TargetPreviewsCount == tgtPrevsCount &&
                       string.Equals(SourceCardId, entry.SourceCardId ?? string.Empty, StringComparison.Ordinal) &&
                       string.Equals(TargetCardId, entry.TargetCardId ?? string.Empty, StringComparison.Ordinal);
            }

            public bool Equals(EntryFingerprint other) =>
                ReferenceEquals(Reference, other.Reference) &&
                Sequence == other.Sequence &&
                EntryType == other.EntryType &&
                string.Equals(FallbackLine, other.FallbackLine, StringComparison.Ordinal);
        }

        private sealed class CachedSegment
        {
            public int StartIndex;
            public EntryFingerprint[] Fingerprints;
            public List<CombatLogCompactRowModel> UnfoldedRows;
            public bool HasDivider;
            public string DividerTurnGroupKey;
            public bool Claimed;
        }

        private readonly List<(int start, int endExclusive)> _segmentRanges = new List<(int, int)>(24);
        private List<CachedSegment> _cachedSegments = new List<CachedSegment>(24);
        private List<CachedSegment> _nextSegments = new List<CachedSegment>(24);
        private readonly Dictionary<BattleCombatLogEntryDto, CachedSegment> _lookupByFirstRef =
            new Dictionary<BattleCombatLogEntryDto, CachedSegment>(24);
        private readonly List<CombatLogCompactRowModel> _outputRows = new List<CombatLogCompactRowModel>(128);
        private GameLanguage _cachedLanguage = (GameLanguage)(-1);

        internal int SegmentsReusedCount { get; private set; }
        internal int SegmentsBuiltCount { get; private set; }

        public void Clear()
        {
            _cachedSegments.Clear();
            _nextSegments.Clear();
            _lookupByFirstRef.Clear();
            _segmentRanges.Clear();
            _outputRows.Clear();
            _cachedLanguage = (GameLanguage)(-1);
        }

        public List<CombatLogCompactRowModel> BuildRows(
            IReadOnlyList<BattleCombatLogEntryDto> entries,
            IReadOnlyList<string> fallbackLines,
            Func<string, string> cardNameResolver,
            Func<string, bool> isPowerUpkeepCard = null,
            ISet<string> collapsedTurnKeys = null)
        {
            var count = Math.Max(entries != null ? entries.Count : 0, fallbackLines != null ? fallbackLines.Count : 0);
            _outputRows.Clear();
            if (count == 0)
            {
                _cachedSegments.Clear();
                return _outputRows;
            }

            var currentLanguage = After333Localization.CurrentLanguage;
            if (_cachedLanguage != currentLanguage)
            {
                _cachedSegments.Clear();
                _cachedLanguage = currentLanguage;
            }

            _segmentRanges.Clear();
            var segStart = 0;
            for (var i = 1; i < count; i++)
            {
                var entry = entries != null && i < entries.Count ? entries[i] : null;
                if (CombatLogCompactRowModel.IsSegmentBoundary(entry))
                {
                    _segmentRanges.Add((segStart, i));
                    segStart = i;
                }
            }
            _segmentRanges.Add((segStart, count));

            _lookupByFirstRef.Clear();
            for (var i = 0; i < _cachedSegments.Count; i++)
            {
                var seg = _cachedSegments[i];
                seg.Claimed = false;
                if (seg.Fingerprints.Length > 0 && seg.Fingerprints[0].Reference != null &&
                    !_lookupByFirstRef.ContainsKey(seg.Fingerprints[0].Reference))
                {
                    _lookupByFirstRef.Add(seg.Fingerprints[0].Reference, seg);
                }
            }

            _nextSegments.Clear();
            for (var s = 0; s < _segmentRanges.Count; s++)
            {
                var (start, endExclusive) = _segmentRanges[s];
                var len = endExclusive - start;
                var firstEntry = entries != null && start < entries.Count ? entries[start] : null;
                CachedSegment matched = null;

                if (firstEntry != null &&
                    _lookupByFirstRef.TryGetValue(firstEntry, out var candidate) &&
                    !candidate.Claimed &&
                    SegmentMatches(candidate, entries, fallbackLines, start, len))
                {
                    matched = candidate;
                }
                else if (firstEntry == null)
                {
                    for (var c = 0; c < _cachedSegments.Count; c++)
                    {
                        var fallbackCandidate = _cachedSegments[c];
                        if (!fallbackCandidate.Claimed &&
                            SegmentMatches(fallbackCandidate, entries, fallbackLines, start, len))
                        {
                            matched = fallbackCandidate;
                            break;
                        }
                    }
                }

                if (matched != null)
                {
                    matched.Claimed = true;
                    var delta = start - matched.StartIndex;
                    if (delta != 0)
                    {
                        var rows = matched.UnfoldedRows;
                        for (var r = 0; r < rows.Count; r++)
                        {
                            if (rows[r].SourceIndex >= 0)
                            {
                                rows[r].SourceIndex += delta;
                            }
                        }
                        matched.StartIndex = start;
                    }
                    SegmentsReusedCount++;
                    _nextSegments.Add(matched);
                }
                else
                {
                    SegmentsBuiltCount++;
                    _nextSegments.Add(BuildSegment(entries, fallbackLines, start, endExclusive, cardNameResolver, isPowerUpkeepCard));
                }
            }

            // Swap cached segment buffers cleanly without allocation.
            var swap = _cachedSegments;
            _cachedSegments = _nextSegments;
            _nextSegments = swap;
            _nextSegments.Clear();
            _lookupByFirstRef.Clear();

            for (var s = 0; s < _cachedSegments.Count; s++)
            {
                var seg = _cachedSegments[s];
                var rows = seg.UnfoldedRows;
                if (rows.Count == 0) continue;

                if (seg.HasDivider)
                {
                    var divider = rows[0];
                    var isCollapsed = collapsedTurnKeys != null &&
                                      !string.IsNullOrEmpty(seg.DividerTurnGroupKey) &&
                                      collapsedTurnKeys.Contains(seg.DividerTurnGroupKey);
                    divider.IsTurnCollapsed = isCollapsed;
                    _outputRows.Add(divider);
                    if (!isCollapsed)
                    {
                        for (var r = 1; r < rows.Count; r++)
                        {
                            _outputRows.Add(rows[r]);
                        }
                    }
                }
                else
                {
                    for (var r = 0; r < rows.Count; r++)
                    {
                        _outputRows.Add(rows[r]);
                    }
                }
            }

            return _outputRows;
        }

        private static bool SegmentMatches(
            CachedSegment segment,
            IReadOnlyList<BattleCombatLogEntryDto> entries,
            IReadOnlyList<string> fallbackLines,
            int start,
            int length)
        {
            if (segment.Fingerprints == null || segment.Fingerprints.Length != length) return false;
            for (var i = 0; i < length; i++)
            {
                var idx = start + i;
                var entry = entries != null && idx < entries.Count ? entries[idx] : null;
                var fallback = fallbackLines != null && idx < fallbackLines.Count ? fallbackLines[idx] : string.Empty;
                if (!segment.Fingerprints[i].Matches(entry, fallback)) return false;
            }

            return true;
        }

        private static CachedSegment BuildSegment(
            IReadOnlyList<BattleCombatLogEntryDto> entries,
            IReadOnlyList<string> fallbackLines,
            int start,
            int endExclusive,
            Func<string, string> cardNameResolver,
            Func<string, bool> isPowerUpkeepCard)
        {
            var length = endExclusive - start;
            var fingerprints = new EntryFingerprint[length];
            for (var i = 0; i < length; i++)
            {
                var idx = start + i;
                var entry = entries != null && idx < entries.Count ? entries[idx] : null;
                var fallback = fallbackLines != null && idx < fallbackLines.Count ? fallbackLines[idx] : string.Empty;
                fingerprints[i] = new EntryFingerprint(entry, fallback);
            }

            var rows = new List<CombatLogCompactRowModel>(Math.Min(length, 16));
            CombatLogCompactRowModel.BuildRangeRows(
                entries, fallbackLines, start, endExclusive, cardNameResolver, isPowerUpkeepCard, rows);

            var hasDivider = rows.Count > 0 && rows[0].Kind == CombatLogRowKind.TurnDivider;
            var dividerKey = string.Empty;
            if (hasDivider)
            {
                dividerKey = rows[0].TurnGroupKey ?? string.Empty;
                CombatLogCompactRowModel.PopulateTurnDividerSummary(rows[0], rows, 1, entries);
            }

            return new CachedSegment
            {
                StartIndex = start,
                Fingerprints = fingerprints,
                UnfoldedRows = rows,
                HasDivider = hasDivider,
                DividerTurnGroupKey = dividerKey,
            };
        }
    }
}
