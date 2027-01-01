using UnityEngine;
using UnityEngine.Scripting;

namespace Project333.Runtime.Application.Accounts
{
    // Java invokes these by name with UnitySendMessage on Android IL2CPP builds.
    [Preserve]
    internal sealed class AppIntegrityAndroidCallbackReceiver : MonoBehaviour
    {
        [Preserve]
        public void OnPlayIntegrityTokenReceived(string payload)
        {
            AndroidPlayIntegrityBridge.HandleSuccess(payload);
        }

        [Preserve]
        public void OnPlayIntegrityError(string payload)
        {
            AndroidPlayIntegrityBridge.HandleError(payload);
        }
    }
}
