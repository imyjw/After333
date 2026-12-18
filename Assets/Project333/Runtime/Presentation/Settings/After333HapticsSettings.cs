using System;
using UnityEngine;

namespace Project333.Runtime.Presentation.Settings
{
    // Vibration on/off (user 2026-12-18, CC-20261218-05): on by default, saved per device.
    public static class After333HapticsSettings
    {
        public const string EnabledKey = "After333.Haptics.Enabled";

        public static event Action Changed;

        public static bool IsEnabled { get; private set; } = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize() => Load();

        public static void Load() => IsEnabled = PlayerPrefs.GetInt(EnabledKey, 1) != 0;

        public static void SetEnabled(bool enabled)
        {
            if (IsEnabled == enabled) return;
            IsEnabled = enabled;
            PlayerPrefs.SetInt(EnabledKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
