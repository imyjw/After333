using System.Collections.Generic;
using UnityEngine;

namespace Project333.Runtime.Presentation.Battle
{
    // Presentation clocks only. Legality, Piercing recipients and damage belong to the shared gateway.
    internal static class HuashanSwordQiPresentationAssets
    {
        internal const string CardId = "Huashan_1st_Disciple";
        internal const string ElderCardId = "HuashanElder";
        internal const string AssassinCardId = "Assassin";
        internal const string MasterAssassinCardId = "MasterAssassin";
        internal const float FrameRate = 18f;
        internal const float LaunchDuration = 3f / FrameRate;
        internal const float HitDuration = 4f / FrameRate;
        // Seconds to cross one front-to-rear tile spacing; short rear-row hits stay short.
        internal const float FlightSecondsPerTile = .16f;
        internal const float MinFlightDuration = .05f;
        internal const float MaxFlightDuration = .32f;
        internal const float MaxTotalDuration = LaunchDuration + MaxFlightDuration + HitDuration;
        // Crescent center in the 512px cells, at the unit's sword height.
        internal static readonly Vector2 BodyPoint = new Vector2(.5f, .4f);
        private static Sprite[] _launch, _fly, _hit;

        internal static IReadOnlyList<Sprite> LaunchFrames => LoadFrames(ref _launch, "Launch");
        internal static IReadOnlyList<Sprite> FlyFrames => LoadFrames(ref _fly, "Fly");
        internal static IReadOnlyList<Sprite> HitFrames => LoadFrames(ref _hit, "Hit");

        // Huashan units and Assassin/MasterAssassin launch the same white sword qi.
        internal static bool IsSwordQiAttacker(string cardId) =>
            cardId == CardId || cardId == ElderCardId || cardId == AssassinCardId || cardId == MasterAssassinCardId;

        // Only Piercing Huashan units continue flying to the rear tile on front-row strikes.
        internal static bool UsesPiercingSwordQi(string cardId) => cardId == CardId || cardId == ElderCardId;

        internal static float GetFlightDuration(float tiles) =>
            Mathf.Clamp(tiles * FlightSecondsPerTile, MinFlightDuration, MaxFlightDuration);

        private static Sprite[] LoadFrames(ref Sprite[] cache, string name)
        {
            if (cache != null) return cache;
            cache = Resources.LoadAll<Sprite>("Project333/Units/Huashan_1st_Disciple/SwordQi/" + name);
            if (cache.Length == 0) { cache = null; return null; }
            System.Array.Sort(cache, (a, b) => string.CompareOrdinal(a.name, b.name));
            return cache;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() { _launch = _fly = _hit = null; }
    }
}
