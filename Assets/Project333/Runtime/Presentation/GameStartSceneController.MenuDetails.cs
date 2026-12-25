using System;
using System.Collections.Generic;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Draft;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Startup
{
    public sealed partial class GameStartSceneController
    {
        private Image _profileIcon;
        private RectTransform _runHistoryRoot;
        private readonly List<Image> _runHistoryIcons = new List<Image>();
        private string _shownStartRunHistory;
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
            var historyObject = new GameObject("RunHistory", typeof(RectTransform));
            _runHistoryRoot = historyObject.GetComponent<RectTransform>();
            _runHistoryRoot.SetParent(_accountInfoPanel, false);
            _runHistoryRoot.anchorMin = Vector2.zero;
            _runHistoryRoot.anchorMax = Vector2.one;
            _runHistoryRoot.offsetMin = Vector2.zero;
            _runHistoryRoot.offsetMax = Vector2.zero;
            _runHistoryRoot.gameObject.SetActive(false);
        }

        private Image ChevronPart(string part, float y, float angle)
        {
            var image = StartMenuStyle.Decoration(_accountInfoPanel, part, new Vector2(1, .5f),
                new Vector2(-29, y), new Vector2(21, 5), null, StartMenuStyle.Gold);
            image.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
            return image;
        }

        private static string ResolveStartMenuRunHistory()
        {
            if (AccountSessionState.ActiveRunOutcomeHistory != null)
            {
                return AccountSessionState.ActiveRunOutcomeHistory;
            }

            var wins = Math.Max(0, AccountSessionState.ActiveRunWins);
            var losses = Math.Max(0, AccountSessionState.ActiveRunLosses);
            if (wins == 0 && losses == 0)
            {
                return string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(AccountSessionState.ActiveRunId) &&
                string.Equals(DraftRunSessionState.ServerRunId, AccountSessionState.ActiveRunId, StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrEmpty(DraftRunSessionState.OutcomeHistory))
            {
                var local = AccountSessionState.NormalizeRunOutcomeHistory(DraftRunSessionState.OutcomeHistory);
                int w = 0, l = 0;
                for (int i = 0; i < local.Length; i++)
                {
                    if (local[i] == 'W') w++;
                    else if (local[i] == 'L') l++;
                }

                if (w == wins && l == losses)
                {
                    return local;
                }
            }

            return AccountSessionState.NormalizeRunOutcomeHistory(new string('W', wins) + new string('L', losses));
        }

        private void RefreshMenuProgress()
        {
            if (_runHistoryRoot == null) return;
            var available = CanOpenAccountProfile && !_isStartingRun && !_serverUnreachable && !_authFailed;
            _arrowTop.enabled = _arrowBottom.enabled = available;
            _profileIcon.enabled = available;
            var isSavedDeckRun = available && AccountSessionState.HasSavedDraftDeck && !_showDevelopmentSmokePanel;
            var history = isSavedDeckRun ? ResolveStartMenuRunHistory() : string.Empty;
            var showMarkers = isSavedDeckRun && history.Length > 0;
            _runHistoryRoot.gameObject.SetActive(showMarkers);

            var rect = _accountInfoText.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(available ? 101 : 22, showMarkers ? 56 : 8);
            rect.offsetMax = new Vector2(-55, -8);

            if (!showMarkers)
            {
                _shownStartRunHistory = string.Empty;
                return;
            }

            float panelWidth = _accountInfoPanel.rect.width > 1f ? _accountInfoPanel.rect.width : _accountInfoPanelSize.x;
            float leftX = 101f;
            float availWidth = Mathf.Max(80f, panelWidth - leftX - 55f);
            bool twoRows = history.Length > 17;
            float iconSize = twoRows ? 18f : 20f;
            float stepX = twoRows ? 22f : 23f;
            int cols = Mathf.Max(1, Mathf.FloorToInt((availWidth + (stepX - iconSize)) / stepX));
            int rows = (history.Length + cols - 1) / cols;
            float rowStepY = twoRows ? 22f : 24f;
            float firstRowY = rows <= 1 ? 33f : 44f;

            bool rebuildSprites = !string.Equals(_shownStartRunHistory, history, StringComparison.Ordinal);
            _shownStartRunHistory = history;
            while (_runHistoryIcons.Count < history.Length)
            {
                int idx = _runHistoryIcons.Count;
                var icon = StartMenuStyle.Decoration(_runHistoryRoot, "Result" + idx, Vector2.zero,
                    Vector2.zero, Vector2.one * iconSize, null, Color.white);
                _runHistoryIcons.Add(icon);
            }

            for (int i = 0; i < _runHistoryIcons.Count; i++)
            {
                var icon = _runHistoryIcons[i];
                if (i < history.Length)
                {
                    icon.gameObject.SetActive(true);
                    if (rebuildSprites || icon.sprite == null)
                    {
                        icon.sprite = LobbyArt.Icon(history[i] == 'W' ? LobbyArt.Mark.WinStar : LobbyArt.Mark.LossCross);
                        icon.color = Color.white;
                    }
                    int col = i % cols;
                    int row = i / cols;
                    int rowCount = Math.Min(cols, history.Length - row * cols);
                    float rowWidth = (rowCount - 1) * stepX + iconSize;
                    float rowStartX = leftX + (availWidth - rowWidth) * 0.5f;
                    var iconRect = icon.rectTransform;
                    iconRect.anchorMin = iconRect.anchorMax = Vector2.zero;
                    iconRect.pivot = new Vector2(0.5f, 0.5f);
                    iconRect.sizeDelta = new Vector2(iconSize, iconSize);
                    iconRect.anchoredPosition = new Vector2(rowStartX + col * stepX + iconSize * 0.5f, firstRowY - row * rowStepY);
                }
                else
                {
                    icon.gameObject.SetActive(false);
                }
            }
        }
    }
}
