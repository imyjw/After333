using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project333.Runtime.Presentation.Battle
{
    // A-413 military robot dog (2026-11-23): the Attack animation (5 frames @12 fps) fires its back-mounted
    // rifle on frames 1-3; the bullet-burst VFX shoots two tracer rounds per presented hit (3연타 -> 6 rounds,
    // 1/24 s apart) from the muzzle to the target, each ending in a small spark/dust impact. RifleBurst.wav
    // (Tools/Audio/A413RifleBurst, synth candidate chosen by the user) has its six gunshots at the same
    // times, first one at FirstShotDelay. Presentation clocks only: hit counts and damage come from the
    // battle state. Sheets from Tools/Art/PixelStyle/Characters/RobotDog/robot_dog_sprites.py.
    // CardId matches A413Rules.CardId.
    public static class A413PresentationAssets
    {
        public const string CardId = "A-413";
        public const string BulletResourcePath = "Project333/Units/A-413/Bullet";
        public const string ImpactResourcePath = "Project333/Units/A-413/Impact";
        public const string AttackSoundResourcePath = "Project333/Units/A-413/Audio/RifleBurst";
        public const int BulletFrameCount = 2;
        public const int ImpactFrameCount = 5;
        public const float AttackSoundVolume = .45f;

        public const float AttackFrameRate = 12f;
        public const float AttackClipDuration = 5f / AttackFrameRate;
        public const float FirstShotDelay = 1f / AttackFrameRate;      // Attack frame 1: first muzzle flash = first gunshot
        public const float FiringWindow = 3f / AttackFrameRate;        // frames 1-3 show muzzle flashes
        public const float MaxShotInterval = 1f / 24f;                 // RifleBurst.wav gunshot spacing
        public const int RoundsPerHit = 2;
        public const int MaxRounds = 12;
        public const float BulletSpeedCellsPerSecond = 10f;
        public const float MinFlightDuration = .08f;
        public const float MaxFlightDuration = .22f;
        public const float ImpactFrameRate = 20f;
        public const float ImpactDuration = ImpactFrameCount / ImpactFrameRate;

        // Muzzle exit on the Attack firing frames, normalized in the attacker cell (x from the left, y up).
        public static readonly Vector2 MuzzlePoint = new Vector2(.71f, .398f);
        // 16 native px VFX cells against the 64 px unit cell keep one pixel grain with the unit.
        public const float BulletCellScale = 16f / 64f;
        public const float ImpactCellScale = 16f / 64f;

        private static Sprite[] s_bullet, s_impact;

        public static IReadOnlyList<Sprite> BulletFrames => Load(ref s_bullet, BulletResourcePath);
        public static IReadOnlyList<Sprite> ImpactFrames => Load(ref s_impact, ImpactResourcePath);

        public static int GetRoundCount(int presentedHits)
        {
            return Mathf.Clamp(Mathf.Max(1, presentedHits) * RoundsPerHit, RoundsPerHit, MaxRounds);
        }

        public static float GetShotInterval(int rounds)
        {
            return rounds <= 1 ? 0f : Mathf.Min(MaxShotInterval, FiringWindow / rounds);
        }

        private static AudioClip s_attackSound;

        public static AudioClip AttackSound
        {
            get
            {
                if (s_attackSound == null) s_attackSound = Resources.Load<AudioClip>(AttackSoundResourcePath);
                return s_attackSound;
            }
        }

        public static float GetShotTime(int round, int rounds)
        {
            return FirstShotDelay + round * GetShotInterval(rounds);
        }

        public static float GetFlightDuration(float distanceInCells)
        {
            return Mathf.Clamp(distanceInCells / BulletSpeedCellsPerSecond, MinFlightDuration, MaxFlightDuration);
        }

        /// <summary>Seconds until the last round hits.</summary>
        public static float GetContactDelay(int presentedHits, float distanceInCells)
        {
            var rounds = GetRoundCount(presentedHits);
            return GetShotTime(rounds - 1, rounds) + GetFlightDuration(distanceInCells);
        }

        /// <summary>Upper bound used before the views are known (longest flight).</summary>
        public static float GetMaxTotalDuration(int presentedHits)
        {
            var rounds = GetRoundCount(presentedHits);
            return GetShotTime(rounds - 1, rounds) + MaxFlightDuration + ImpactDuration;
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
        private static void ResetCache()
        {
            s_bullet = s_impact = null;
            s_attackSound = null;
        }
    }
}
