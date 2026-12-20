using System;
using UnityEngine;

namespace Project333.Runtime.Presentation.Settings
{
    // Frame rate (user 2026-12-18, CC-20261218-08): 60 fps by default for smoother dragging and scrolling, 30 to
    // save battery. Unity's mobile default was 30 because nothing set Application.targetFrameRate. Saved per device.
    public static class After333DisplaySettings
    {
        public const string FrameRateKey = "After333.Display.FrameRate";
        public const int LowFrameRate = 30;
        public const int HighFrameRate = 60;
        public const int DefaultFrameRate = HighFrameRate;

        public static event Action Changed;

        public static int FrameRate { get; private set; } = DefaultFrameRate;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            Load();
            Apply();
            UnityEngine.Application.focusChanged -= HandleApplicationFocusChanged;
            UnityEngine.Application.focusChanged += HandleApplicationFocusChanged;
        }

        private static void HandleApplicationFocusChanged(bool hasFocus)
        {
            if (hasFocus)
            {
                NotifyApplicationResumed();
            }
        }

        // Re-apply frame rate cap after Android backgrounding, Google Sign-In, or rewarded ad overlays,
        // where some devices reset the surface target frame rate (AG-20261220-02).
        internal static void NotifyApplicationResumed()
        {
            if (UnityEngine.Application.isPlaying)
            {
                Apply();
            }
        }

        public static void Load() => FrameRate = Normalize(PlayerPrefs.GetInt(FrameRateKey, DefaultFrameRate));

        public static int Normalize(int framesPerSecond) => framesPerSecond <= LowFrameRate ? LowFrameRate : HighFrameRate;

        // Built apps and Editor Play Mode alike (CC-20261218-12), so Play Mode feels like the device. Play-mode tests
        // wait for real player frames with PlayerLoopFrames.Next(), not bare editor ticks. In Play Mode / built apps,
        // disable QualitySettings.vSyncCount so Windows / high-refresh displays also respect the 30/60 target rate
        // without mutating ProjectSettings/QualitySettings.asset in EditMode (AG-20261220-01).
        public static void Apply()
        {
            if (UnityEngine.Application.isPlaying)
            {
                QualitySettings.vSyncCount = 0;
            }

            UnityEngine.Application.targetFrameRate = FrameRate;
        }

        public static void SetFrameRate(int framesPerSecond)
        {
            var value = Normalize(framesPerSecond);
            FrameRate = value;
            PlayerPrefs.SetInt(FrameRateKey, value);
            PlayerPrefs.Save();
            Apply();
            Changed?.Invoke();
        }
    }
}
