using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.PackOpening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Startup
{
    // Card Pack Opening entry on Start screen (AG-20261213-02): a button between "상점" and "보유 카드"
    // that displays the unopened pack count badge ("카드팩 (N)") and opens CardPackOpening_VSlice.
    public sealed partial class GameStartSceneController
    {
        public const string CardPacksButtonName = "CardPacksButton";

        private Button _cardPacksButton;
        private Text _cardPacksButtonLabel;
        private bool _cardPacksButtonRuntimeCreated;

        public Button CardPacksButton => _cardPacksButton;

        private void EnsureCardPacksButton()
        {
            if (_shopButton == null) return;
            var parent = _shopButton.transform.parent;
            if (_cardPacksButton == null && parent != null && parent.Find(CardPacksButtonName) is Transform existing)
                _cardPacksButton = existing.GetComponent<Button>();
            if (_cardPacksButton == null)
            {
                var clone = Instantiate(_shopButton.gameObject, parent, false);
                clone.name = CardPacksButtonName;
                _cardPacksButton = clone.GetComponent<Button>();
                _cardPacksButton.onClick = new Button.ButtonClickedEvent();
                _cardPacksButtonRuntimeCreated = true;
                _editorAuthoringChangeCount++;
            }

            if (_cardPacksButtonRuntimeCreated && _cardPacksButton.transform.parent == parent)
            {
                var desiredIndex = _shopButton.transform.GetSiblingIndex() + 1;
                if (_cardPacksButton.transform.GetSiblingIndex() < _shopButton.transform.GetSiblingIndex())
                    desiredIndex = _shopButton.transform.GetSiblingIndex();
                _cardPacksButton.transform.SetSiblingIndex(desiredIndex);
            }

            _cardPacksButtonLabel = null;
            foreach (var candidate in _cardPacksButton.GetComponentsInChildren<Text>(true))
            {
                if (!string.Equals(candidate.name, IconMenuPackBadgeLabelName, System.StringComparison.Ordinal))
                {
                    _cardPacksButtonLabel = candidate;
                    break;
                }
            }
            _cardPacksButton.onClick.RemoveListener(OpenCardPackOpeningSceneFromUi);
            _cardPacksButton.onClick.AddListener(OpenCardPackOpeningSceneFromUi);
            RefreshCardPacksButton();
        }

        private void RefreshCardPacksButton()
        {
            if (_cardPacksButton == null) return;
            if (IsTutorialPracticeMode)
            {
                _cardPacksButton.interactable = false;
                if (_cardPacksButtonLabel != null) _cardPacksButtonLabel.text = After333Localization.T("start.card_packs");
                return;
            }

            _cardPacksButton.gameObject.SetActive(_useServerAccount);
            _cardPacksButton.interactable =
                AccountSessionState.IsAuthenticated &&
                !_isAuthenticating &&
                !_serverUnreachable &&
                !IsAccountSetupPending &&
                !IsAccountAuthBusy &&
                !_isStartingRun;

            if (_cardPacksButtonLabel != null)
            {
                var count = AccountSessionState.IsAuthenticated ? AccountSessionState.TotalUnopenedPackCount : 0;
                _cardPacksButtonLabel.text = count > 0
                    ? After333Localization.Tf("start.card_packs_count", count)
                    : After333Localization.T("start.card_packs");
            }
            RefreshCardPacksCountBadge();
        }

        public void OpenCardPackOpeningSceneFromUi()
        {
            if (IsTutorialPracticeMode) return;
            if (!AccountSessionState.IsAuthenticated)
            {
                SetStatus(After333Localization.T("start.login_required_action"));
                RefreshUi();
                return;
            }

            var sceneName = CardPackOpeningNavigation.SceneName;
            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(sceneName))
            {
                SetStatus(After333Localization.T("start.scene_missing_card_packs"));
                RefreshUi();
                return;
            }

            CardPackOpeningNavigation.PrepareEntry("GameStart_VSlice");
            SceneManager.LoadScene(sceneName);
        }
    }
}
