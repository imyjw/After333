using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Online;
using UnityEngine;

namespace Project333.Runtime.Presentation.Startup
{
    // Automatic return to an interrupted battle (user decision 2026-12-12, CC-20261212-05). The start
    // screen no longer has a '전투 재접속' button: once the saved login or Google sign-in is confirmed, the
    // shared BattleAutoReturnCoordinator asks the server and goes straight back to a battle it reports.
    public sealed partial class GameStartSceneController : IBattleAutoReturnHost
    {
        public const string LegacyReconnectButtonName = "ReconnectPvpButton";

        // Not while signing in, signing out, starting a run, waiting for the server or for the
        // consent/nickname step: the same conditions the reconnect button needed to be pressable.
        public bool CanLeaveForBattleAutoReturn =>
            !IsTutorialPracticeMode &&
            _useServerAccount &&
            AccountSessionState.IsAuthenticated &&
            !_isAuthenticating &&
            !IsAccountAuthBusy &&
            !_isStartingRun &&
            !_authFailed &&
            !_serverUnreachable &&
            !IsAccountSetupPending;

        public bool ReportsBattleReconnectStatus => false;

        private void RegisterBattleAutoReturnHost()
        {
            if (IsTutorialPracticeMode) return;
            BattleAutoReturnCoordinator.Register(this);
        }

        private void UnregisterBattleAutoReturnHost()
        {
            BattleAutoReturnCoordinator.Unregister(this);
        }

        // Called after every account load (saved login, refresh token, Google sign-in): check at once
        // instead of waiting for the next interval. The coordinator waits until this screen is idle.
        private void RequestBattleAutoReturnCheck()
        {
            if (IsTutorialPracticeMode) return;
            BattleAutoReturnCoordinator.RequestCheck();
        }

        // Scenes saved before 2026-12-12 still contain the button (CenterPanel/ButtonLayout). Play mode
        // drops it; in the Editor the scene is marked changed so the user can save it without the button.
        private void RemoveLegacyReconnectButton()
        {
            var transforms = GetComponentsInChildren<Transform>(true);
            for (var i = 0; i < transforms.Length; i++)
            {
                var candidate = transforms[i];
                if (candidate == null || candidate == transform || candidate.name != LegacyReconnectButtonName)
                {
                    continue;
                }

                var buttonObject = candidate.gameObject;
                buttonObject.SetActive(false);
                _editorAuthoringChangeCount++;
                if (UnityEngine.Application.isPlaying)
                {
                    Destroy(buttonObject);
                }
                else
                {
                    DestroyImmediate(buttonObject);
                }
            }
        }
    }
}
