using UnityEngine;

namespace Project333.Runtime.Presentation.Settings
{
    // Short device vibration (CC-20261218-05). Android uses the system vibrator for a 40 ms pulse; iOS has only
    // Handheld.Vibrate. Editor and desktop do nothing. Respects the 진동 setting.
    public static class After333Haptics
    {
        public const long TurnStartPulseMilliseconds = 40;

        // Counts requests that passed the setting, so tests can check the decision without a device.
        public static int RequestedPulseCount { get; private set; }

        public static void PulseTurnStart()
        {
            if (!After333HapticsSettings.IsEnabled) return;
            RequestedPulseCount++;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!TryAndroidPulse(TurnStartPulseMilliseconds)) Handheld.Vibrate();
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static bool TryAndroidPulse(long milliseconds)
        {
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator == null || !vibrator.Call<bool>("hasVibrator")) return true;
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        if (version.GetStatic<int>("SDK_INT") >= 26)
                        {
                            using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                            using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, -1))
                                vibrator.Call("vibrate", effect);
                        }
                        else
                        {
                            vibrator.Call("vibrate", milliseconds);
                        }
                    }
                }
                return true;
            }
            catch (System.Exception)
            {
                return false;
            }
        }
#endif
    }
}
