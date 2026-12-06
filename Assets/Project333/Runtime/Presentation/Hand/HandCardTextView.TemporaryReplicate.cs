using Project333.Runtime.Presentation.Battle;
using UnityEngine;

namespace Project333.Runtime.Presentation.Hand
{
    public sealed partial class HandCardTextView
    {
        public static readonly Color TemporaryReplicateTint = new Color(0.784f, 0.941f, 1f, 1f);
        public const float TemporaryReplicateMinAlpha = 0.80f;
        public const float TemporaryReplicateMaxAlpha = 1.00f;
        public const float TemporaryReplicatePulsePeriodSeconds = 2.0f;

        private TemporaryReplicateHourglass _temporaryReplicateHourglass;

        public static Color EvaluateTemporaryReplicateArtworkColor(
            Color baseColor,
            bool isTemporaryReplicate,
            bool isFocused,
            float timeSeconds)
        {
            if (!isTemporaryReplicate)
            {
                return baseColor;
            }

            var tinted = new Color(
                baseColor.r * TemporaryReplicateTint.r,
                baseColor.g * TemporaryReplicateTint.g,
                baseColor.b * TemporaryReplicateTint.b,
                1f);
            if (isFocused)
            {
                return tinted;
            }

            var phase = 0.5f + 0.5f * Mathf.Sin(timeSeconds * (2f * Mathf.PI / TemporaryReplicatePulsePeriodSeconds));
            tinted.a = Mathf.Lerp(TemporaryReplicateMinAlpha, TemporaryReplicateMaxAlpha, phase);
            return tinted;
        }

        private void RefreshTemporaryReplicateHourglass()
        {
            var isTemporary = _handCardView != null && _handCardView.HasCard && _handCardView.IsTemporaryReplicate;
            var artwork = TutorialArtwork;
            TemporaryReplicateHourglass.Present(ref _temporaryReplicateHourglass, artwork, isTemporary);
            if (artwork == null || !isTemporary)
            {
                return;
            }

            var isFocused = _isRuntimeDragActive ||
                            (_handCardView != null &&
                             (_handCardView.HighlightState == BattleHighlightState.Selected ||
                              _handCardView.HighlightState == BattleHighlightState.MulliganSelected));
            artwork.color = EvaluateTemporaryReplicateArtworkColor(
                artwork.color,
                isTemporaryReplicate: true,
                isFocused: isFocused,
                timeSeconds: Time.unscaledTime);
        }
    }
}
