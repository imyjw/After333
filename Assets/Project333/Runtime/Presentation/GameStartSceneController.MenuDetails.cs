using Project333.Runtime.Application.Accounts;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Startup
{
    public sealed partial class GameStartSceneController
    {
        private Image _profileIcon, _progressTrack, _progressFill;
        private readonly Image[] _lossPips = new Image[3];
        private Image _arrowTop, _arrowBottom;

        // Runtime only. Keep the editable scene, tutorial copy and the user's anchors intact.
        private void ConfigureMenuDetails()
        {
            if (_dailyDungeonButton != null)
            {
                _dailyDoneMark = StartMenuStyle.Decoration(_dailyDungeonButton.transform, "Done",
                    Vector2.one, new Vector2(-31, -31), Vector2.one * 40,
                    LoadStartMenuIconSprite("StartIcon_Done"), Color.white);
                _dailyDoneMark.gameObject.SetActive(false);
            }

            if (_tutorialButton != null && _tutorialButtonLabel != null)
            {
                StartMenuStyle.Frame(_tutorialButton.image);
                StartMenuStyle.PressTint(_tutorialButton);
                StartMenuStyle.Decoration(_tutorialButton.transform, "Book", new Vector2(0, .5f),
                    new Vector2(50, 0), Vector2.one * 52, LoadStartMenuIconSprite("StartIcon_Book"), Color.white);
                _tutorialButtonLabel.rectTransform.offsetMin = new Vector2(77, 6);
                _tutorialButtonLabel.rectTransform.offsetMax = new Vector2(-22, -6);
                _tutorialButtonLabel.color = IconLabelColor;
                _tutorialButtonLabel.fontStyle = FontStyle.Bold;
            }

            if (_accountInfoPanel == null || _accountInfoText == null) return;
            StartMenuStyle.Frame(_accountInfoPanel.GetComponent<Image>());
            _profileIcon = StartMenuStyle.Decoration(_accountInfoPanel, "ProfileIcon",
                new Vector2(0, .5f), new Vector2(53, 0), Vector2.one * 64,
                LoadStartMenuIconSprite("StartIcon_Profile"), Color.white);
            _arrowTop = ChevronPart("ArrowTop", 6, -45);
            _arrowBottom = ChevronPart("ArrowBottom", -6, 45);
            _accountInfoText.alignment = TextAnchor.MiddleLeft;
            _accountInfoText.resizeTextForBestFit = true;
            _accountInfoText.resizeTextMaxSize = _accountInfoFontSize;
            _accountInfoText.resizeTextMinSize = 16;
            _accountInfoText.verticalOverflow = VerticalWrapMode.Truncate;
            _progressTrack = StartMenuStyle.Decoration(_accountInfoPanel, "RunProgress",
                new Vector2(0, 0), new Vector2(101, 17), new Vector2(309, 8), null, new Color32(66, 79, 101, 255));
            _progressTrack.rectTransform.pivot = new Vector2(0, .5f);
            _progressFill = StartMenuStyle.Decoration(_progressTrack.transform, "Wins",
                new Vector2(0, .5f), Vector2.zero, Vector2.zero, null, StartMenuStyle.Gold);
            _progressFill.rectTransform.pivot = new Vector2(0, .5f);
            for (int i = 0; i < _lossPips.Length; i++)
            {
                var pip = StartMenuStyle.Decoration(_progressTrack.transform, "Loss" + i,
                    new Vector2(1, .5f), new Vector2(29 + i * 26, 0), Vector2.one * 12, null, Color.white);
                pip.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                _lossPips[i] = pip;
            }
        }

        private Image ChevronPart(string part, float y, float angle)
        {
            var image = StartMenuStyle.Decoration(_accountInfoPanel, part, new Vector2(1, .5f),
                new Vector2(-29, y), new Vector2(21, 5), null, StartMenuStyle.Gold);
            image.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
            return image;
        }

        private void RefreshMenuProgress()
        {
            if (_progressTrack == null) return;
            var available = CanOpenAccountProfile && !_isStartingRun && !_serverUnreachable && !_authFailed;
            _arrowTop.enabled = _arrowBottom.enabled = available;
            _profileIcon.enabled = available;
            var showProgress = available && AccountSessionState.HasSavedDraftDeck && !_showDevelopmentSmokePanel;
            _progressTrack.gameObject.SetActive(showProgress);
            var rect = _accountInfoText.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(available ? 101 : 22, showProgress ? 27 : 8);
            rect.offsetMax = new Vector2(-55, -8);
            if (!showProgress) return;
            float fraction = Mathf.Clamp01(AccountSessionState.ActiveRunWins / 33f);
            _progressFill.rectTransform.sizeDelta = new Vector2(_progressTrack.rectTransform.sizeDelta.x * fraction, 8);
            for (var i = 0; i < _lossPips.Length; i++)
                _lossPips[i].color = i < AccountSessionState.ActiveRunLosses
                    ? new Color32(255, 91, 86, 255) : new Color32(102, 115, 139, 255);
        }
    }
}
