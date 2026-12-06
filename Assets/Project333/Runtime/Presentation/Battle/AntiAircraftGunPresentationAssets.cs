using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project333.Runtime.Presentation.Battle
{
    // 대공포 (2026-11-25): the Attack animation (5 frames @12 fps) fires on frame 1 (muzzle blast, barrel recoil); the
    // shell VFX leaves the muzzle at that moment and flies almost straight (user request: not a lob, only a slight
    // lift) to the target, where a flak burst goes off. Presentation clocks only: damage comes from the battle
    // state. Sheets from Tools/Art/PixelStyle/Characters/AAGun/aa_gun_sprites.py. CardId matches
    // AntiAircraftGunRules.CardId.
    public static class AntiAircraftGunPresentationAssets
    {
        public const string CardId = "AntiAircraftGun";
        public const string ShellResourcePath = "Project333/Units/AntiAircraftGun/Shell";
        public const string BurstResourcePath = "Project333/Units/AntiAircraftGun/FlakBurst";
        public const int ShellFrameCount = 2;
        public const int BurstFrameCount = 7;

        public const float AttackFrameRate = 12f;
        public const float LaunchDelay = 1f / AttackFrameRate;          // Attack frame 1: muzzle blast
        public const float ShellSpeedCellsPerSecond = 12f;
        public const float MinFlightDuration = .10f;
        public const float MaxFlightDuration = .28f;
        public const float BurstFrameRate = 16f;
        public const float BurstDuration = BurstFrameCount / BurstFrameRate;

        // Muzzle exit on Attack frame 1 (barrel recoiled), native (54.3, 21.4) in the 64 px cell, normalized
        // from the bottom-left.
        public static readonly Vector2 MuzzlePoint = new Vector2(54.3f / 64f, (64f - 21.4f) / 64f);
        // Peak lift of the near-straight path, as a fraction of the cell side (a lob would be ~1).
        public const float ArcLift = .08f;
        // The flak burst is centred slightly above the target's shared impact point.
        public const float BurstLift = .08f;
        // Native cell sizes relative to the 64 px unit cell: keeps one pixel grain with the unit.
        public const float ShellCellScale = 16f / 64f;
        public const float BurstCellScale = 32f / 64f;

        private static Sprite[] s_shell, s_burst;

        public static IReadOnlyList<Sprite> ShellFrames => Load(ref s_shell, ShellResourcePath);
        public static IReadOnlyList<Sprite> BurstFrames => Load(ref s_burst, BurstResourcePath);

        public static float GetFlightDuration(float distanceInCells)
        {
            return Mathf.Clamp(distanceInCells / ShellSpeedCellsPerSecond, MinFlightDuration, MaxFlightDuration);
        }

        public static float GetContactDelay(float distanceInCells)
        {
            return LaunchDelay + GetFlightDuration(distanceInCells);
        }

        /// <summary>Upper bound used before the views are known (longest flight).</summary>
        public static float MaxTotalDuration => LaunchDelay + MaxFlightDuration + BurstDuration;

        /// <summary>Near-straight path: a straight line plus a small sine lift; returns position and tangent.</summary>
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
        private static void ResetCache() => s_shell = s_burst = null;
    }
}
