using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Cards;
using UnityEngine;

namespace Project333.Runtime.Presentation.Battle
{
    // 네크로노미콘 (2026-12-23): during Master's Attack animation (4 frames @12 fps), the floating grimoire's
    // eye opens and launches a dark void-purple & eldritch-green energy orb on frame 2 toward the target,
    // where it bursts on impact. Purely visual; damage resolution remains server/domain authoritative.
    public static class NecronomiconPresentationAssets
    {
        public const string CardId = NecronomiconRules.CardId;
        public const string OrbSheetResourcePath = "Project333/Presentation/Necronomicon/DarkOrbSheet";
        public const string BurstSheetResourcePath = "Project333/Presentation/Necronomicon/DarkBurstSheet";
        public const int OrbFrameCount = 4;
        public const int BurstFrameCount = 6;

        public const float AttackFrameRate = 12f;
        public const float LaunchDelay = 2f / AttackFrameRate;          // Attack frame 2: orb launches from open pages
        public const float OrbSpeedCellsPerSecond = 10f;
        public const float MinFlightDuration = 0.14f;
        public const float MaxFlightDuration = 0.32f;
        public const float OrbFrameRate = 20f;
        public const float BurstFrameRate = 16f;
        public const float BurstDuration = BurstFrameCount / BurstFrameRate;

        // Measured open-page launch point in Master/Weapons/Necronomicon/Attack.png frame 2 (512x512 cell), normalized from bottom-left.
        public static readonly Vector2 LaunchPoint = new Vector2(460f / 512f, (512f - 296f) / 512f);

        public const float ArcLift = 0.06f;
        public const float OrbCellScale = 24f / 64f;
        public const float BurstCellScale = 36f / 64f;

        public static bool IsNecronomiconAttack(string attackerCardId, string equippedWeaponCardId)
        {
            return string.Equals(attackerCardId, "master", StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(equippedWeaponCardId, CardId, StringComparison.Ordinal);
        }

        public static IReadOnlyList<Sprite> OrbFrames =>
            SangunClawSlashVfx.GetFrames(OrbSheetResourcePath, OrbFrameCount);

        public static IReadOnlyList<Sprite> BurstFrames =>
            SangunClawSlashVfx.GetFrames(BurstSheetResourcePath, BurstFrameCount);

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
    }
}
