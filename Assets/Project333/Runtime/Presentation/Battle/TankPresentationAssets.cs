using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project333.Runtime.Presentation.Battle
{
    // 탱크 (2026-11-24): the Attack animation (5 frames @12 fps) fires the main gun on frame 1 (muzzle blast,
    // recoil); the shell VFX leaves the muzzle at that moment, flies straight to the target and explodes.
    // Presentation clocks only: damage comes from the battle state. Sheets from
    // Tools/Art/PixelStyle/Characters/Tank/tank_sprites.py. CardId matches TankRules.CardId.
    public static class TankPresentationAssets
    {
        public const string CardId = "Tank";
        public const string ShellResourcePath = "Project333/Units/Tank/Shell";
        public const string ExplosionResourcePath = "Project333/Units/Tank/Explosion";
        // Firing sound (Tools/Audio/TankCannon): played when the Attack animation starts; its blast sits at
        // LaunchDelay. No impact layer: impacts use the shared UnitHit sound.
        public const string AttackSoundResourcePath = "Project333/Units/Tank/Audio/CannonFire";
        public const float AttackSoundVolume = .5f;
        public const int ShellFrameCount = 2;
        public const int ExplosionFrameCount = 7;

        public const float AttackFrameRate = 12f;
        public const float LaunchDelay = 1f / AttackFrameRate;          // Attack frame 1: muzzle blast
        public const float ShellSpeedCellsPerSecond = 14f;
        public const float MinFlightDuration = .10f;
        public const float MaxFlightDuration = .26f;
        public const float ExplosionFrameRate = 16f;
        public const float ExplosionDuration = ExplosionFrameCount / ExplosionFrameRate;

        // Muzzle exit on Attack frame 1 (gun recoiled), normalized in the attacker cell (x from the left, y up).
        // Native (54, 45.5) in the 64 px cell: first column past the recoiled muzzle brake, barrel centre row.
        public static readonly Vector2 MuzzlePoint = new Vector2(54f / 64f, (64f - 45.5f) / 64f);
        // Native cell sizes relative to the 64 px unit cell: keeps one pixel grain with the unit.
        public const float ShellCellScale = 16f / 64f;
        public const float ExplosionCellScale = 32f / 64f;

        private static Sprite[] s_shell, s_explosion;
        private static AudioClip s_attackSound;

        public static AudioClip AttackSound
        {
            get
            {
                if (s_attackSound == null) s_attackSound = Resources.Load<AudioClip>(AttackSoundResourcePath);
                return s_attackSound;
            }
        }

        public static IReadOnlyList<Sprite> ShellFrames => Load(ref s_shell, ShellResourcePath);
        public static IReadOnlyList<Sprite> ExplosionFrames => Load(ref s_explosion, ExplosionResourcePath);

        public static float GetFlightDuration(float distanceInCells)
        {
            return Mathf.Clamp(distanceInCells / ShellSpeedCellsPerSecond, MinFlightDuration, MaxFlightDuration);
        }

        public static float GetContactDelay(float distanceInCells)
        {
            return LaunchDelay + GetFlightDuration(distanceInCells);
        }

        /// <summary>Upper bound used before the views are known (longest flight).</summary>
        public static float MaxTotalDuration => LaunchDelay + MaxFlightDuration + ExplosionDuration;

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
        private static void ResetCache()
        {
            s_shell = s_explosion = null;
            s_attackSound = null;
        }
    }
}
