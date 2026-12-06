using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project333.Runtime.Presentation.Battle
{
    // Presentation clocks and resources for Phoenix's flame breath; combat stays owned by the battle gateway.
    internal static class PhoenixPresentationAssets
    {
        internal const string CardId = "Phoenix";
        internal const string FlameSheetResourcePath = "Project333/Presentation/Phoenix/PhoenixFlameSheet";
        // Attack.anim is 4 frames at 12fps: frame 0 wind-up, frames 1-2 beak open, frame 3 recover.
        internal const float WindupDuration = 1f / 12f;
        internal const float BreathDuration = 4f / 12f;
        // Flame sheet frames are 48x16 native px: inlet at x=2 (beak), outlet at x=46 (target).
        internal const float FlameInlet = 2f / 48f;
        internal const float FlameOutlet = 46f / 48f;
        internal const float FlameAspect = 128f / 384f;
        // Gap in front of the beak (in attacker cell widths) so the stream is visible after the approach.
        internal const float StandOff = 0.6f;
        // Open-beak pose (Attack frames 1-2) used for the stand-off position.
        internal static readonly Vector2 MouthAnchor = new Vector2(0.72f, 0.31f);

        // Measured beak tips on the 512px Attack.png cells (native 8px grain).
        internal static Vector2 GetMouthAnchor(float attackElapsed)
        {
            var frame = Mathf.FloorToInt(attackElapsed * 12f);
            if (frame <= 0) return new Vector2(0.84f, 0.41f);
            if (frame == 1) return new Vector2(0.72f, 0.305f);
            if (frame == 2) return new Vector2(0.72f, 0.32f);
            return new Vector2(0.84f, 0.35f);
        }

        private static Sprite[] _flame;
        private static AudioClip _breathSound;

        internal static IReadOnlyList<Sprite> FlameFrames
        {
            get
            {
                if (_flame != null) return _flame;
                _flame = Resources.LoadAll<Sprite>(FlameSheetResourcePath);
                if (_flame.Length == 0) { _flame = null; return null; }
                Array.Sort(_flame, (a, b) => string.CompareOrdinal(a.name, b.name));
                return _flame;
            }
        }

        // Reuses the existing fire-breath clip (registered through After333SoundEffects when played).
        internal static AudioClip BreathSound
        {
            get
            {
                if (_breathSound == null)
                    _breathSound = Resources.Load<AudioClip>("Project333/Audio/RedDragon/FireBreath");
                return _breathSound;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            _flame = null;
            _breathSound = null;
        }
    }
}
