using System;
using UnityEngine;

namespace Project333.Runtime.Presentation.Settings
{
    public enum CombatLogTextSizeOption
    {
        Small = 0,
        Normal = 1,
        Large = 2,
    }

    public enum CombatLogOpacityOption
    {
        Light = 0,
        Normal = 1,
        Dark = 2,
    }

    public static class After333CombatLogSettings
    {
        private const string ExpandedKey = "After333.CombatLog.Expanded";
        private const string HiddenKey = "After333.CombatLog.Hidden";
        private const string TextSizeKey = "After333.CombatLog.TextSize";
        private const string OpacityKey = "After333.CombatLog.Opacity";

        public static event Action Changed;

        public static bool IsExpanded { get; private set; }
        public static bool IsHidden { get; private set; }
        public static CombatLogTextSizeOption TextSize { get; private set; } = CombatLogTextSizeOption.Normal;
        public static CombatLogOpacityOption BackgroundOpacity { get; private set; } = CombatLogOpacityOption.Normal;

        public static float TextScale => TextSize switch
        {
            CombatLogTextSizeOption.Small => 0.86f,
            CombatLogTextSizeOption.Large => 1.15f,
            _ => 1.0f,
        };

        public static float BackgroundOpacityScale => BackgroundOpacity switch
        {
            CombatLogOpacityOption.Light => 0.62f,
            CombatLogOpacityOption.Dark => 1.22f,
            _ => 1.0f,
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            Reload();
        }

        public static void Reload()
        {
            IsExpanded = PlayerPrefs.GetInt(ExpandedKey, 0) != 0;
            IsHidden = PlayerPrefs.GetInt(HiddenKey, 0) != 0;
            var rawSize = PlayerPrefs.GetInt(TextSizeKey, (int)CombatLogTextSizeOption.Normal);
            TextSize = Enum.IsDefined(typeof(CombatLogTextSizeOption), rawSize)
                ? (CombatLogTextSizeOption)rawSize
                : CombatLogTextSizeOption.Normal;
            var rawOpacity = PlayerPrefs.GetInt(OpacityKey, (int)CombatLogOpacityOption.Normal);
            BackgroundOpacity = Enum.IsDefined(typeof(CombatLogOpacityOption), rawOpacity)
                ? (CombatLogOpacityOption)rawOpacity
                : CombatLogOpacityOption.Normal;
            Changed?.Invoke();
        }

        public static void SetExpanded(bool expanded)
        {
            if (IsExpanded == expanded)
            {
                PlayerPrefs.SetInt(ExpandedKey, expanded ? 1 : 0);
                return;
            }

            IsExpanded = expanded;
            PlayerPrefs.SetInt(ExpandedKey, expanded ? 1 : 0);
            Changed?.Invoke();
        }

        public static void SetHidden(bool hidden)
        {
            if (IsHidden == hidden)
            {
                PlayerPrefs.SetInt(HiddenKey, hidden ? 1 : 0);
                return;
            }

            IsHidden = hidden;
            PlayerPrefs.SetInt(HiddenKey, hidden ? 1 : 0);
            Changed?.Invoke();
        }

        public static void SetWindowMode(bool hidden, bool expanded)
        {
            var changed = IsHidden != hidden || IsExpanded != expanded;
            IsHidden = hidden;
            IsExpanded = expanded;
            PlayerPrefs.SetInt(HiddenKey, hidden ? 1 : 0);
            PlayerPrefs.SetInt(ExpandedKey, expanded ? 1 : 0);
            if (changed)
            {
                Changed?.Invoke();
            }
        }

        public static void SetTextSize(CombatLogTextSizeOption size)
        {
            if (TextSize == size)
            {
                PlayerPrefs.SetInt(TextSizeKey, (int)size);
                return;
            }

            TextSize = size;
            PlayerPrefs.SetInt(TextSizeKey, (int)size);
            Changed?.Invoke();
        }

        public static void SetBackgroundOpacity(CombatLogOpacityOption opacity)
        {
            if (BackgroundOpacity == opacity)
            {
                PlayerPrefs.SetInt(OpacityKey, (int)opacity);
                return;
            }

            BackgroundOpacity = opacity;
            PlayerPrefs.SetInt(OpacityKey, (int)opacity);
            Changed?.Invoke();
        }

        public static void Save()
        {
            PlayerPrefs.Save();
        }
    }
}
