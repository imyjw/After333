using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project333.Runtime.Presentation.Battle
{
    // 오크 주술사 (2026-11-29): during the Attack animation (3 frames @12 fps), a dark-crimson aura gathers at
    // the coiled staff tip and launches a dark-crimson energy orb on frame 2 toward the target, where it bursts.
    // Presentation clocks only; damage resolution remains server/domain authoritative.
    public static class OrcShamanPresentationAssets
    {
        public const string CardId = "OrcShaman";
        public const string AuraResourcePath = "Project333/Units/OrcShaman/StaffAura";
        public const string OrbResourcePath = "Project333/Units/OrcShaman/DarkOrb";
        public const string BurstResourcePath = "Project333/Units/OrcShaman/DarkBurst";
        public const int AuraFrameCount = 4;
        public const int OrbFrameCount = 4;
        public const int BurstFrameCount = 6;

        public const float AttackFrameRate = 12f;
        public const float LaunchDelay = 2f / AttackFrameRate;          // Attack frame 2: staff extended
        public const float AuraFrameRate = 16f;
        public const float AuraDuration = AuraFrameCount / AuraFrameRate;
        public const float OrbSpeedCellsPerSecond = 10f;
        public const float MinFlightDuration = 0.14f;
        public const float MaxFlightDuration = 0.32f;
        public const float OrbFrameRate = 20f;
        public const float BurstFrameRate = 16f;
        public const float BurstDuration = BurstFrameCount / BurstFrameRate;

        // Measured staff tip in OrcShaman/Attack.png (512x512 cells), normalized from bottom-left.
        public static readonly Vector2 StaffChargeStartPoint = new Vector2(312f / 512f, (512f - 404f) / 512f);
        public static readonly Vector2 StaffTipPoint = new Vector2(400f / 512f, (512f - 452f) / 512f);

        public const float ArcLift = 0.06f;
        public const float AuraCellScale = 24f / 64f;
        public const float OrbCellScale = 22f / 64f;
        public const float BurstCellScale = 34f / 64f;

        private static Sprite[] s_aura, s_orb, s_burst;

        public static IReadOnlyList<Sprite> AuraFrames => Load(ref s_aura, AuraResourcePath);
        public static IReadOnlyList<Sprite> OrbFrames => Load(ref s_orb, OrbResourcePath);
        public static IReadOnlyList<Sprite> BurstFrames => Load(ref s_burst, BurstResourcePath);

        public static float GetFlightDuration(float distanceInCells)
        {
            return Mathf.Clamp(distanceInCells / OrbSpeedCellsPerSecond, MinFlightDuration, MaxFlightDuration);
        }

        public static float GetContactDelay(float distanceInCells)
        {
            return LaunchDelay + GetFlightDuration(distanceInCells);
        }

        /// <summary>Upper bound used before the views are known (longest flight).</summary>
        public static float MaxTotalDuration => LaunchDelay + MaxFlightDuration + BurstDuration;

        public static Vector2 FlightPoint(Vector2 start, Vector2 end, float cellSide, float t, out Vector2 tangent)
        {
            t = Mathf.Clamp01(t);
            var lift = cellSide * ArcLift;
            var baseLine = end - start;
            var position = start + baseLine * t + Vector2.up * (lift * Mathf.Sin(t * Mathf.PI));
            tangent = baseLine + Vector2.up * (lift * Mathf.PI * Mathf.Cos(t * Mathf.PI));
            return position;
        }

        private static Sprite[] Load(ref Sprite[] cache, string path)
        {
            if (cache != null && cache.Length > 0 && cache[0] != null) return cache;
            cache = Resources.LoadAll<Sprite>(path);
            Array.Sort(cache, (a, b) => FrameIndex(a).CompareTo(FrameIndex(b)));
            return cache;
        }

        private static int FrameIndex(Sprite sprite)
        {
            var name = sprite.name;
            var underscore = name.LastIndexOf('_');
            return underscore >= 0 && int.TryParse(name.Substring(underscore + 1), out var index) ? index : 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => s_aura = s_orb = s_burst = null;
    }
}
