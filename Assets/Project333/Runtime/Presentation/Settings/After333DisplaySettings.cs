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
        }

        public static void Load() => FrameRate = Normalize(PlayerPrefs.GetInt(FrameRateKey, DefaultFrameRate));

        public static int Normalize(int framesPerSecond) => framesPerSecond <= LowFrameRate ? LowFrameRate : HighFrameRate;

        // Built apps and Editor Play Mode alike (CC-20261218-12), so Play Mode feels like the device. Play-mode tests
        // wait for real player frames with PlayerLoopFrames.Next(), not bare editor ticks. Only the target is set:
        // where VSync is on (Windows, Game view) the display rate still wins, which is fine.
        public static void Apply() => UnityEngine.Application.targetFrameRate = FrameRate;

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
