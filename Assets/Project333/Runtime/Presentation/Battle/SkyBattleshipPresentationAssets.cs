using System.Collections.Generic;
using UnityEngine;

namespace Project333.Runtime.Presentation.Battle
{
    // Presentation constants & cached pixel-art sprites for SkyBattleship's Yamato plasma cannon VFX.
    // Combat packets and legality remain gateway-owned.
    public static class SkyBattleshipPresentationAssets
    {
        public const string CardId = "SkyBattleship";
        public const string BeamSheetResourcePath = "Project333/Presentation/SkyBattleship/SkyBattleshipBeamSheet";
        public const string ImpactSheetResourcePath = "Project333/Presentation/SkyBattleship/SkyBattleshipImpactSheet";
        public const int BeamFrameCount = 4;
        public const int ImpactFrameCount = 6;
        public const float BeamFramesPerSecond = 16f;
        public const float ImpactFramesPerSecond = 14f;
        public const float DefaultWindupDuration = 0.20f;
        public const float BeamDuration = 0.28f;
        public const float ImpactDuration = ImpactFrameCount / ImpactFramesPerSecond;

        // Exact normalized muzzle points on the 512x512 SkyBattleship Attack.png cells (pixel y from the top):
        // Charge frames (f0-f1): x=460, y=376; Firing frames (f2-f3, recoil -2 art px): x=448, y=380.
        // 2026-11-22: the user moved every sprite frame 64px (8 art px) lower so the ship sits lower on the
        // board; the muzzle points follow (previously y=312/316).
        public static readonly Vector2 ChargeEmitterPoint = new Vector2(460f / 512f, (512f - 376f) / 512f);
        public static readonly Vector2 FireEmitterPoint = new Vector2(448f / 512f, (512f - 380f) / 512f);

        public static IReadOnlyList<Sprite> BeamFrames =>
            SangunClawSlashVfx.GetFrames(BeamSheetResourcePath, BeamFrameCount);

        public static IReadOnlyList<Sprite> ImpactFrames =>
            SangunClawSlashVfx.GetFrames(ImpactSheetResourcePath, ImpactFrameCount);

        /// <summary>
        /// Syncs the charge phase to Attack[0..1] (first 2/6 of the 6-frame Attack clip) so the cannon beam
        /// fires on Attack[2] regardless of the clip's configured sample rate.
        /// </summary>
        public static float ResolveWindupDuration(float attackClipDurationSeconds)
        {
            if (attackClipDurationSeconds <= 0.05f)
            {
                return DefaultWindupDuration;
            }

            return Mathf.Clamp(attackClipDurationSeconds * (2f / 6f), 0.12f, 0.35f);
        }
    }
}
