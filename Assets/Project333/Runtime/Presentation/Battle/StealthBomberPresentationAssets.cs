using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project333.Runtime.Presentation.Battle
{
    // Stealth bomber attack (2026-11-23): the Attack animation opens the bomb bay and drops a missile
    // (released on frame 3 of 5 at 12 fps); the missile VFX takes over on frame 4, drops a little,
    // ignites, curves into the target and explodes. Sheets from
    // Tools/Art/PixelStyle/Characters/StealthBomber/stealth_bomber_sprites.py.
    // CardId matches StealthBomberRules.CardId (card added 2026-11-23).
    public static class StealthBomberPresentationAssets
    {
        public const string CardId = "StealthBomber";
        public const string MissileResourcePath = "Project333/Units/StealthBomber/Missile";
        public const string ExplosionResourcePath = "Project333/Units/StealthBomber/Explosion";
        public const int MissileFrameCount = 3;     // 0-1 lit missile, 2 smoke puff
        public const int ExplosionFrameCount = 8;

        // Attack sheet: 5 frames @12fps; the sprite missile disappears from frame 4 (index 4) on.
        public const float AttackFrameRate = 12f;
        public const float SpawnDelay = 4f / AttackFrameRate;
        public const float DropDuration = .1f;
        public const float FlightDuration = .36f;
        public const float ExplosionFrameRate = 16f;
        public const float ExplosionDuration = ExplosionFrameCount / ExplosionFrameRate;
        public const float ContactDelay = SpawnDelay + DropDuration + FlightDuration;
        public const float TotalDuration = ContactDelay + ExplosionDuration;

        // Missile body centre in the attacker cell on Attack frame 3 (normalized, y up).
        public static readonly Vector2 ReleasePoint = new Vector2(.5625f, .125f);
        // Native cell sizes relative to the 64px unit cell: keeps one pixel grain with the unit.
        public const float MissileCellScale = 24f / 64f;
        public const float ExplosionCellScale = 48f / 64f;
        // How far the released missile sinks before igniting (unit-cell fraction).
        public const float DropDistance = .05f;

        private static Sprite[] s_missile, s_explosion;

        public static IReadOnlyList<Sprite> MissileFrames => Load(ref s_missile, MissileResourcePath);
        public static IReadOnlyList<Sprite> ExplosionFrames => Load(ref s_explosion, ExplosionResourcePath);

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

        // Quadratic path: from the release point it first keeps sinking/gliding forward, then dives
        // (or climbs) into the target. Returns position and tangent at progress t (0..1).
        public static Vector2 FlightPoint(Vector2 start, Vector2 end, float cellSide, float t, out Vector2 tangent)
        {
            var control = new Vector2(start.x + (end.x - start.x) * .35f, Mathf.Min(start.y, end.y) - cellSide * .12f);
            t = Mathf.Clamp01(t);
            var u = 1f - t;
            tangent = 2f * u * (control - start) + 2f * t * (end - control);
            return u * u * start + 2f * u * t * control + t * t * end;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => s_missile = s_explosion = null;
    }
}
