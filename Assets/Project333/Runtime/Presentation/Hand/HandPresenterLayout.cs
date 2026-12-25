using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project333.Runtime.Presentation.Hand
{
    public readonly struct HandCardFanLayout
    {
        public HandCardFanLayout(Vector2 anchoredPosition, float rotationDegrees, float scale, float normalizedPosition)
        {
            AnchoredPosition = anchoredPosition;
            RotationDegrees = rotationDegrees;
            Scale = scale;
            NormalizedPosition = normalizedPosition;
        }

        public Vector2 AnchoredPosition { get; }

        public float RotationDegrees { get; }

        public float Scale { get; }

        public float NormalizedPosition { get; }
    }

    [Serializable]
    public sealed class HandCardCountSpacing
    {
        [SerializeField, Min(0f)] private float _twoCards = 250f;
        [SerializeField, Min(0f)] private float _threeCards = 225f;
        [SerializeField, Min(0f)] private float _fourCards = 200f;
        [SerializeField, Min(0f)] private float _fiveCards = 175f;
        [SerializeField, Min(0f)] private float _sixCards = 150f;
        [SerializeField, Min(0f)] private float _sevenCards = 125f;
        [SerializeField, Min(0f)] private float _eightCards = 100f;
        [SerializeField, Min(0f)] private float _nineCards = 75f;
        [SerializeField, Min(0f)] private float _tenCards = 50f;

        public float GetSpacing(int count)
        {
            var spacing = count switch
            {
                <= 1 => 0f,
                2 => _twoCards,
                3 => _threeCards,
                4 => _fourCards,
                5 => _fiveCards,
                6 => _sixCards,
                7 => _sevenCards,
                8 => _eightCards,
                9 => _nineCards,
                _ => _tenCards
            };
            return Mathf.Max(0f, spacing);
        }

        public HandCardCountSpacing Copy() => (HandCardCountSpacing)MemberwiseClone();
    }

    public static class HandPresenterLayout
    {
        public const float ExpandedMaxRotationCapDegrees = 10f;
        public const float ExpandedMinRotationTwoCardsDegrees = 2.5f;
        public const float CostVisibleMinimumWidthRatio = 0.45f;
        public const float ExpandedMinimumLargeHandScale = 0.74f;
        public const float ExpandedSelectedMaxViewportHeightRatio = 0.43f;
        public const float ExpandedUnselectedBottomMargin = 6f;
        public const float ExpandedSelectedBottomMargin = 20f;
        public const float ExpandedSelectedEdgeMarginX = 16f;

        public static HandCardFanLayout ApplyExpansion(HandCardFanLayout layout, bool expanded)
        {
            if (expanded) return layout;
            const float compactScale = 0.48f;
            return new HandCardFanLayout(layout.AnchoredPosition * compactScale + new Vector2(0, -24),
                layout.RotationDegrees, layout.Scale * compactScale, layout.NormalizedPosition);
        }

        /// <summary>
        /// Auto-adjusts the fan's maximum outer tilt angle by card count (flat for 1 card, subtle 2.5° for 2 cards,
        /// gradually widening up to 10° at 10 cards, never exceeding the configured cap).
        /// </summary>
        public static float CalculateAdaptiveMaxRotationDegrees(int visibleCardCount, float configuredMaxRotationDegrees)
        {
            if (visibleCardCount <= 1 || configuredMaxRotationDegrees <= 0f)
            {
                return 0f;
            }

            var cap = Mathf.Min(configuredMaxRotationDegrees, ExpandedMaxRotationCapDegrees);
            var minAngle = Mathf.Min(cap, ExpandedMinRotationTwoCardsDegrees);
            var t = Mathf.InverseLerp(2f, 10f, visibleCardCount);
            return Mathf.Lerp(minAngle, cap, t);
        }

        /// <summary>
        /// Computes a compact, readable expanded base scale that keeps small hands prominent (3 cards > 0.92)
        /// while gently shrinking large hands (6..10 cards) so lower battlefield tiles stay visible.
        /// </summary>
        public static float CalculateExpandedBaseScale(int visibleCardCount, float configuredMinimumLargeHandScale)
        {
            if (visibleCardCount <= 3)
            {
                return 0.96f;
            }

            var minScale = Mathf.Min(Mathf.Clamp(configuredMinimumLargeHandScale, 0.55f, 0.92f), ExpandedMinimumLargeHandScale);
            var t = Mathf.InverseLerp(3f, 10f, visibleCardCount);
            return Mathf.Lerp(0.96f, minScale, t);
        }

        /// <summary>
        /// Guarantees every card's top-left cost badge remains visible while preventing small/medium hands
        /// from sprawling unnecessarily over the lower side tiles.
        /// </summary>
        public static float CalculateExpandedSpacing(
            float configuredSpacing,
            int visibleCardCount,
            Vector2 cardSize,
            float baseScale)
        {
            if (visibleCardCount <= 1)
            {
                return 0f;
            }

            var scaledWidth = Mathf.Max(1f, cardSize.x * baseScale);
            var minCostVisibleSpacing = scaledWidth * CostVisibleMinimumWidthRatio;

            // Keep 4..7 card hands disciplined near the center corridor to minimize covering side tiles,
            // while never compressing below the cost-visibility floor.
            var resolved = Mathf.Max(configuredSpacing, minCostVisibleSpacing);
            if (visibleCardCount >= 5 && visibleCardCount <= 7)
            {
                var corridorFriendlyMax = Mathf.Lerp(scaledWidth * 0.72f, scaledWidth * 0.56f, Mathf.InverseLerp(5f, 7f, visibleCardCount));
                resolved = Mathf.Clamp(resolved, minCostVisibleSpacing, Mathf.Max(minCostVisibleSpacing, corridorFriendlyMax));
            }

            return resolved;
        }

        /// <summary>
        /// Computes the complete expanded or compact hand fan in-place (zero allocations) with:
        /// 1) Card-count-adaptive fan angle & gentle arch,
        /// 2) Cost-visible minimum spacing,
        /// 3) Clean bottom-edge visibility for unselected expanded cards with minimal vertical intrusion,
        /// 4) Organic neighbor parting around a selected card,
        /// 5) Viewport horizontal fitting + strict 4-edge screen clamping for the selected card.
        /// </summary>
        public static void ComputeHandLayouts(
            List<HandCardFanLayout> outputLayouts,
            int visibleCardCount,
            bool isExpanded,
            int selectedVisibleIndex,
            bool selectedCardAlwaysExpanded,
            float configuredSpacing,
            Vector2 cardSize,
            IReadOnlyList<Vector2> pivots,
            float configuredMaxRotationDegrees,
            float configuredMinimumLargeHandScale,
            float configuredSelectedLift,
            float configuredSelectedScaleMultiplier,
            float viewportWidth,
            float viewportHeight,
            float bottomPadding)
        {
            outputLayouts.Clear();
            if (visibleCardCount <= 0)
            {
                return;
            }

            var adaptiveAngle = CalculateAdaptiveMaxRotationDegrees(visibleCardCount, configuredMaxRotationDegrees);
            var baseScale = CalculateExpandedBaseScale(visibleCardCount, configuredMinimumLargeHandScale);
            var effectiveSpacing = CalculateExpandedSpacing(configuredSpacing, visibleCardCount, cardSize, baseScale);

            // Subtle, disciplined arch so center cards don't climb high over the lower battlefield tiles.
            var archT = visibleCardCount <= 1 ? 0f : Mathf.InverseLerp(2f, 10f, visibleCardCount);
            var effectiveArcHeight = Mathf.Lerp(4f, 14f, archT);
            var effectiveEdgeDrop = Mathf.Lerp(2f, 10f, archT);

            var hasSelectedExpanded = selectedVisibleIndex >= 0 &&
                                      selectedVisibleIndex < visibleCardCount &&
                                      (isExpanded || selectedCardAlwaysExpanded);

            for (var i = 0; i < visibleCardCount; i++)
            {
                var normalizedPosition = visibleCardCount == 1
                    ? 0f
                    : ((float)i / (visibleCardCount - 1f) * 2f) - 1f;
                var distanceFromCenter = Mathf.Abs(normalizedPosition);
                var curveWeight = 1f - distanceFromCenter;
                var halfSpan = effectiveSpacing * (visibleCardCount - 1f) * 0.5f;

                var x = normalizedPosition * halfSpan;
                var y = (curveWeight * effectiveArcHeight) - (distanceFromCenter * effectiveEdgeDrop);
                var rotation = -normalizedPosition * adaptiveAngle;
                var edgeScale = Mathf.Lerp(1f, 0.96f, distanceFromCenter);
                var scale = baseScale * edgeScale;

                outputLayouts.Add(new HandCardFanLayout(new Vector2(x, y), rotation, scale, normalizedPosition));
            }

            if (isExpanded)
            {
                // Lift unselected expanded cards minimally so every card's bottom edge (including ATK/HP)
                // stays inside the screen without pushing the hand unnecessarily high over the battlefield.
                var minBottomY = float.PositiveInfinity;
                for (var i = 0; i < visibleCardCount; i++)
                {
                    if (i == selectedVisibleIndex) continue;
                    var pivot = GetPivot(pivots, i);
                    var cardMinY = CalculateLowestCornerY(outputLayouts[i], cardSize, pivot);
                    if (cardMinY < minBottomY)
                    {
                        minBottomY = cardMinY;
                    }
                }

                if (minBottomY < float.PositiveInfinity)
                {
                    var minAllowedY = -bottomPadding + ExpandedUnselectedBottomMargin;
                    if (minBottomY < minAllowedY)
                    {
                        var liftY = minAllowedY - minBottomY;
                        for (var i = 0; i < visibleCardCount; i++)
                        {
                            var l = outputLayouts[i];
                            outputLayouts[i] = new HandCardFanLayout(
                                new Vector2(l.AnchoredPosition.x, l.AnchoredPosition.y + liftY),
                                l.RotationDegrees,
                                l.Scale,
                                l.NormalizedPosition);
                        }
                    }
                }
            }

            // Selected card scale & parting of immediate neighbors (only when expanded).
            if (hasSelectedExpanded)
            {
                var sel = outputLayouts[selectedVisibleIndex];
                var safeViewportHeight = viewportHeight > 1f ? viewportHeight : 1080f;
                var maxScaleByHeight = (safeViewportHeight * ExpandedSelectedMaxViewportHeightRatio) / Mathf.Max(1f, cardSize.y);
                var desiredMultiplier = Mathf.Clamp(configuredSelectedScaleMultiplier, 1.05f, 1.32f);
                var selectedScale = Mathf.Min(Mathf.Clamp(sel.Scale * desiredMultiplier, 0.98f, 1.16f), maxScaleByHeight);
                var lift = Mathf.Max(configuredSelectedLift * 0.45f, 36f);

                outputLayouts[selectedVisibleIndex] = new HandCardFanLayout(
                    new Vector2(sel.AnchoredPosition.x, sel.AnchoredPosition.y + lift),
                    0f,
                    selectedScale,
                    sel.NormalizedPosition);

                if (isExpanded && visibleCardCount > 1)
                {
                    ApplySelectedNeighborPush(outputLayouts, selectedVisibleIndex, cardSize, selectedScale);
                }
            }

            // Apply compact mode to non-selected cards when hand is collapsed (preserves compact/expanded toggle).
            if (!isExpanded)
            {
                for (var i = 0; i < visibleCardCount; i++)
                {
                    var keepExpanded = selectedCardAlwaysExpanded && i == selectedVisibleIndex;
                    outputLayouts[i] = ApplyExpansion(outputLayouts[i], keepExpanded);
                }
            }

            // Fit all card x-positions within viewport width without shrinking artwork.
            var safeViewportWidth = viewportWidth > 1f ? viewportWidth : 1920f;
            var fit = CalculateHorizontalFitFactor(outputLayouts, cardSize, pivots, safeViewportWidth);
            if (fit < 1f)
            {
                for (var i = 0; i < visibleCardCount; i++)
                {
                    var l = outputLayouts[i];
                    outputLayouts[i] = new HandCardFanLayout(
                        new Vector2(l.AnchoredPosition.x * fit, l.AnchoredPosition.y),
                        l.RotationDegrees,
                        l.Scale,
                        l.NormalizedPosition);
                }
            }

            // Guarantee the selected card stays 100% inside all 4 edges of the screen.
            if (hasSelectedExpanded)
            {
                var pivot = GetPivot(pivots, selectedVisibleIndex);
                outputLayouts[selectedVisibleIndex] = FitSelectedCardInsideViewport(
                    outputLayouts[selectedVisibleIndex],
                    cardSize,
                    pivot,
                    safeViewportWidth,
                    viewportHeight > 1f ? viewportHeight : 1080f,
                    bottomPadding);
            }
        }

        public static void ApplySelectedNeighborPush(
            IList<HandCardFanLayout> layouts,
            int selectedVisibleIndex,
            Vector2 cardSize,
            float selectedScale)
        {
            if (layouts == null || selectedVisibleIndex < 0 || selectedVisibleIndex >= layouts.Count || layouts.Count <= 1)
            {
                return;
            }

            var basePush = cardSize.x * selectedScale * 0.30f;
            for (var i = 0; i < layouts.Count; i++)
            {
                if (i == selectedVisibleIndex)
                {
                    continue;
                }

                var delta = i - selectedVisibleIndex;
                var distance = Mathf.Abs(delta);
                var direction = delta < 0 ? -1f : 1f;
                var push = basePush * Mathf.Pow(0.62f, distance - 1);
                var l = layouts[i];
                layouts[i] = new HandCardFanLayout(
                    new Vector2(l.AnchoredPosition.x + direction * push, l.AnchoredPosition.y),
                    l.RotationDegrees,
                    l.Scale,
                    l.NormalizedPosition);
            }
        }

        public static HandCardFanLayout FitSelectedCardInsideViewport(
            HandCardFanLayout selectedLayout,
            Vector2 cardSize,
            Vector2 pivot,
            float viewportWidth,
            float viewportHeight,
            float bottomPadding)
        {
            var scale = selectedLayout.Scale;
            var scaledWidth = cardSize.x * scale;
            var scaledHeight = cardSize.y * scale;

            var halfViewportW = Mathf.Max(0f, viewportWidth) * 0.5f;
            var leftExtent = pivot.x * scaledWidth;
            var rightExtent = (1f - pivot.x) * scaledWidth;
            var minX = -halfViewportW + leftExtent + ExpandedSelectedEdgeMarginX;
            var maxX = halfViewportW - rightExtent - ExpandedSelectedEdgeMarginX;
            var clampedX = minX <= maxX
                ? Mathf.Clamp(selectedLayout.AnchoredPosition.x, minX, maxX)
                : 0f;

            var bottomExtent = pivot.y * scaledHeight;
            var topExtent = (1f - pivot.y) * scaledHeight;
            var minY = -bottomPadding + bottomExtent + ExpandedSelectedBottomMargin;
            var maxY = (viewportHeight - bottomPadding) - topExtent - ExpandedSelectedBottomMargin;
            var desiredY = Mathf.Max(selectedLayout.AnchoredPosition.y, minY);
            var clampedY = minY <= maxY
                ? Mathf.Clamp(desiredY, minY, maxY)
                : minY;

            return new HandCardFanLayout(
                new Vector2(clampedX, clampedY),
                0f,
                scale,
                selectedLayout.NormalizedPosition);
        }

        public static float CalculateLowestCornerY(HandCardFanLayout layout, Vector2 cardSize, Vector2 pivot)
        {
            var angle = layout.RotationDegrees * Mathf.Deg2Rad;
            var cos = Mathf.Cos(angle);
            var sin = Mathf.Sin(angle);
            var minY = float.PositiveInfinity;
            var x0 = -pivot.x * cardSize.x;
            var x1 = (1f - pivot.x) * cardSize.x;
            var y0 = -pivot.y * cardSize.y;
            var y1 = (1f - pivot.y) * cardSize.y;

            for (var ix = 0; ix < 2; ix++)
            {
                var u = ix == 0 ? x0 : x1;
                for (var iy = 0; iy < 2; iy++)
                {
                    var v = iy == 0 ? y0 : y1;
                    var cy = layout.AnchoredPosition.y + (u * sin + v * cos) * layout.Scale;
                    if (cy < minY) minY = cy;
                }
            }

            return minY;
        }

        private static Vector2 GetPivot(IReadOnlyList<Vector2> pivots, int index)
        {
            return pivots != null && index >= 0 && index < pivots.Count
                ? pivots[index]
                : new Vector2(0.5f, 0.08f);
        }

        public static string GetCardIdForSlot(IReadOnlyList<string> cardIds, int slotIndex)
        {
            if (slotIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(slotIndex), "Hand slot index cannot be negative.");
            }

            if (cardIds == null || slotIndex >= cardIds.Count)
            {
                return string.Empty;
            }

            return cardIds[slotIndex] ?? string.Empty;
        }

        public static HandCardFanLayout CalculateFanLayout(
            int visibleCardCount,
            int visibleCardIndex,
            float availableWidth,
            float minSpacing,
            float maxSpacing,
            float maxRotationDegrees,
            float arcHeight,
            float edgeDrop,
            float minimumScaleForLargeHands)
        {
            var spacing = Mathf.Clamp(availableWidth / Mathf.Max(1f, visibleCardCount - 1f), minSpacing, maxSpacing);
            return CalculateFanLayoutWithSpacing(visibleCardCount, visibleCardIndex, spacing,
                maxRotationDegrees, arcHeight, edgeDrop, minimumScaleForLargeHands);
        }

        // Explicit spacing for the player's hand. The legacy width-based API above
        // remains available to the opponent hand and other existing callers.
        public static HandCardFanLayout CalculateFanLayoutWithSpacing(
            int visibleCardCount, int visibleCardIndex, float spacing,
            float maxRotationDegrees, float arcHeight, float edgeDrop, float minimumScaleForLargeHands)
        {
            if (visibleCardCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(visibleCardCount), "Visible card count must be positive.");
            }

            if (visibleCardIndex < 0 || visibleCardIndex >= visibleCardCount)
            {
                throw new ArgumentOutOfRangeException(nameof(visibleCardIndex), "Visible card index must be inside the visible hand.");
            }

            if (visibleCardCount == 1)
            {
                return new HandCardFanLayout(
                    Vector2.zero,
                    0f,
                    1f,
                    0f);
            }

            var normalizedPosition = ((float)visibleCardIndex / (visibleCardCount - 1f) * 2f) - 1f;
            var halfSpan = Mathf.Max(0f, spacing) * (visibleCardCount - 1f) * 0.5f;
            var distanceFromCenter = Mathf.Abs(normalizedPosition);
            var curveWeight = 1f - distanceFromCenter;

            var x = normalizedPosition * halfSpan;
            var y = (curveWeight * arcHeight) - (distanceFromCenter * edgeDrop);
            var rotation = -normalizedPosition * maxRotationDegrees;

            var largeHandT = Mathf.InverseLerp(4f, 10f, visibleCardCount);
            var handScale = Mathf.Lerp(1f, minimumScaleForLargeHands, largeHandT);
            var edgeScale = Mathf.Lerp(1f, 0.96f, distanceFromCenter);

            return new HandCardFanLayout(
                new Vector2(x, y),
                rotation,
                handScale * edgeScale,
                normalizedPosition);
        }

        // Keep the largest fraction of the requested spacing whose rotated card
        // rectangles fit inside the viewport. Only x positions change, never size.
        public static float CalculateHorizontalFitFactor(
            IReadOnlyList<HandCardFanLayout> layouts, Vector2 cardSize,
            IReadOnlyList<Vector2> pivots, float viewportWidth)
        {
            if (layouts == null || pivots == null || layouts.Count != pivots.Count)
            {
                throw new ArgumentException("Each hand layout requires its actual card pivot.");
            }

            var lower = 0f;
            var upper = 1f;
            var halfWidth = Mathf.Max(0f, viewportWidth) * 0.5f;
            for (var i = 0; i < layouts.Count; i++)
            {
                var layout = layouts[i];
                var angle = layout.RotationDegrees * Mathf.Deg2Rad;
                var cos = Mathf.Cos(angle);
                var sin = Mathf.Sin(angle);
                var center = ((0.5f - pivots[i].x) * cardSize.x * cos -
                              (0.5f - pivots[i].y) * cardSize.y * sin) * layout.Scale;
                var extent = (Mathf.Abs(cos) * cardSize.x + Mathf.Abs(sin) * cardSize.y) * layout.Scale * 0.5f;
                var minimum = center - extent;
                var maximum = center + extent;
                var x = layout.AnchoredPosition.x;
                if (Mathf.Abs(x) < 0.0001f)
                {
                    if (minimum < -halfWidth || maximum > halfWidth) return 0f;
                    continue;
                }

                var leftLimit = (-halfWidth - minimum) / x;
                var rightLimit = (halfWidth - maximum) / x;
                lower = Mathf.Max(lower, Mathf.Min(leftLimit, rightLimit));
                upper = Mathf.Min(upper, Mathf.Max(leftLimit, rightLimit));
            }

            // An individually oversized card cannot be fitted by spacing alone.
            // Collapse the spread without silently shrinking the user's artwork.
            return lower <= upper ? Mathf.Clamp01(upper) : 0f;
        }

        public static int[] GetSiblingOrderForFan(IReadOnlyList<HandCardFanLayout> layouts, int selectedVisibleIndex)
        {
            if (layouts == null)
            {
                throw new ArgumentNullException(nameof(layouts));
            }

            var orderedIndices = new List<int>(layouts.Count);
            for (var i = 0; i < layouts.Count; i++)
            {
                orderedIndices.Add(i);
            }

            orderedIndices.Sort((leftIndex, rightIndex) =>
            {
                var leftSelected = leftIndex == selectedVisibleIndex;
                var rightSelected = rightIndex == selectedVisibleIndex;
                if (leftSelected != rightSelected)
                {
                    return leftSelected ? 1 : -1;
                }

                var normalizedCompare = layouts[leftIndex].NormalizedPosition.CompareTo(layouts[rightIndex].NormalizedPosition);
                if (normalizedCompare != 0)
                {
                    return normalizedCompare;
                }

                return leftIndex.CompareTo(rightIndex);
            });

            return orderedIndices.ToArray();
        }
    }
}
