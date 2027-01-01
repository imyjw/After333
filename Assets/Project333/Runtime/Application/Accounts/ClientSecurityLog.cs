using System.Diagnostics;
using UnityEngine;

namespace Project333.Runtime.Application.Accounts
{
    // Stage 4 client protection: strips verbose account/auth/integrity diagnostic logs
    // completely from non-Development Release player builds while preserving Editor and
    // Development Build diagnostics.
    public static class ClientSecurityLog
    {
        public static bool IsDevelopmentLoggingEnabled
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return true;
#else
                return false;
#endif
            }
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void LogDev(string message)
        {
            UnityEngine.Debug.Log(message);
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void LogDevWarning(string message)
        {
            UnityEngine.Debug.LogWarning(message);
        }
    }
}
