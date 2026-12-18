using System.Collections;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // EditMode UnityTests resume on editor ticks. In Play mode with a frame-rate cap
    // (After333DisplaySettings) an editor tick can pass without a player frame, so a bare
    // `yield return null` no longer guarantees that Update/LateUpdate ran. Wait for real frames.
    internal static class PlayerLoopFrames
    {
        private const float SafetySeconds = 5f;

        public static IEnumerator Next(int count = 1)
        {
            if (!Application.isPlaying)
            {
                for (var i = 0; i < count; i++) yield return null;
                yield break;
            }

            var target = Time.frameCount + count;
            var deadline = Time.realtimeSinceStartup + SafetySeconds;
            while (Time.frameCount < target && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
        }
    }
}
