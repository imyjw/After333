using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Draft
{
    // CC-20261218-07 (user decision): the tutorial no longer explains the Bonus Dungeon. A small "i" inside the
    // right end of the deck screen's Bonus Dungeon button opens a short explanation instead. Display only:
    // no server request, and the Bonus Dungeon button itself keeps its own behavior.
    // Shown on the real run deck screen; hidden while deck building, in the Daily Dungeon mode (the same
    // button builds the daily deck there) and in the tutorial.
    public sealed partial class DraftSceneController
    {
        public const string BonusDungeonInfoButtonName = "BonusDungeonInfoButton";
        public const string BonusDungeonInfoPopupName = "BonusDungeonInfoPopup";
        private const float BonusDungeonInfoButtonSize = 52f;
        private static readonly Color BonusDungeonInfoGold = new Color(.95f, .79f, .40f, 1f);
        private Button _bonusDungeonInfoButton;
        private GameObject _bonusDungeonInfoPopup;

        public Button BonusDungeonInfoButton => _bonusDungeonInfoButton;
        public bool IsBonusDungeonInfoVisible => _bonusDungeonInfoButton != null && _bonusDungeonInfoButton.gameObject.activeSelf;
        public bool IsBonusDungeonInfoOpen => _bonusDungeonInfoPopup != null;

        private void RefreshBonusDungeonInfoButton()
        {
            var visible = !IsTutorialPracticeMode && !IsDailyDungeonMode && _startPveBattleButton != null && !IsDeckBuildingScene();
            if (!visible)
            {
                if (_bonusDungeonInfoButton != null) _bonusDungeonInfoButton.gameObject.SetActive(false);
                CloseBonusDungeonInfo();
                return;
            }
            EnsureBonusDungeonInfoButton();
            if (_bonusDungeonInfoButton != null && !_bonusDungeonInfoButton.gameObject.activeSelf)
                _bonusDungeonInfoButton.gameObject.SetActive(true);
        }

        // Runtime-only (never saved), a child of the Bonus Dungeon button so it follows the authored layout.
        // Its own Button receives the tap, so the Bonus Dungeon entry is not started by it.
        private void EnsureBonusDungeonInfoButton()
        {
            if (_bonusDungeonInfoButton != null || _startPveBattleButton == null) return;
            var parent = (RectTransform)_startPveBattleButton.transform;
            var existing = parent.Find(BonusDungeonInfoButtonName);
            if (existing != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }

            var buttonObject = new GameObject(BonusDungeonInfoButtonName, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.hideFlags = HideFlags.DontSave;
            var rect = (RectTransform)buttonObject.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(1f, .5f);
            rect.pivot = new Vector2(1f, .5f);
            rect.sizeDelta = new Vector2(BonusDungeonInfoButtonSize, BonusDungeonInfoButtonSize);
            rect.anchoredPosition = new Vector2(-14f, 0f);
            _bonusDungeonInfoButton = buttonObject.GetComponent<Button>();
            NoticeTheme.Button(_bonusDungeonInfoButton);

            var label = CreateBonusDungeonInfoText(rect, "Label", "i", 34, BonusDungeonInfoGold);
            label.fontStyle = FontStyle.Bold;
            _bonusDungeonInfoButton.onClick.AddListener(ToggleBonusDungeonInfo);
            if (UnityEngine.Application.isPlaying) buttonObject.AddComponent<ButtonTouchSound>();
        }

        public void ToggleBonusDungeonInfo()
        {
            if (_bonusDungeonInfoPopup != null) { CloseBonusDungeonInfo(); return; }
            OpenBonusDungeonInfo();
        }

        public void OpenBonusDungeonInfo()
        {
            if (_bonusDungeonInfoPopup != null || _startPveBattleButton == null) return;
            var canvas = _startPveBattleButton.GetComponentInParent<Canvas>();
            var host = canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
            if (host == null) return;

            var popupObject = new GameObject(BonusDungeonInfoPopupName, typeof(RectTransform));
            popupObject.hideFlags = HideFlags.DontSave;
            var popup = (RectTransform)popupObject.transform;
            popup.SetParent(host, false);
            popup.anchorMin = Vector2.zero; popup.anchorMax = Vector2.one;
            popup.offsetMin = popup.offsetMax = Vector2.zero;
            popup.SetAsLastSibling();
            // Tapping outside the panel closes it. The panel is a sibling, so taps on it do not reach the shade.
            var shadeObject = new GameObject("Shade", typeof(RectTransform), typeof(Image), typeof(Button));
            var shade = (RectTransform)shadeObject.transform;
            shade.SetParent(popup, false);
            shade.anchorMin = Vector2.zero; shade.anchorMax = Vector2.one;
            shade.offsetMin = shade.offsetMax = Vector2.zero;
            var shadeImage = shadeObject.GetComponent<Image>();
            shadeImage.color = new Color(0f, 0f, 0f, .6f);
            var shadeButton = shadeObject.GetComponent<Button>();
            shadeButton.transition = Selectable.Transition.None;
            shadeButton.onClick.AddListener(CloseBonusDungeonInfo);

            var panelObject = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            var panel = (RectTransform)panelObject.transform;
            panel.SetParent(popup, false);
            panel.anchorMin = new Vector2(.27f, .27f); panel.anchorMax = new Vector2(.73f, .73f);
            panel.offsetMin = panel.offsetMax = Vector2.zero;
            NoticeTheme.Panel(panelObject.GetComponent<Image>(), true);

            var title = CreateBonusDungeonInfoText(panel, "Title", After333Localization.T("draft.bonus_info_title"), 38, BonusDungeonInfoGold);
            SetBonusDungeonInfoRegion(title.rectTransform, .06f, .80f, .94f, .95f);
            var body = CreateBonusDungeonInfoText(panel, "Body", After333Localization.T("draft.bonus_info_body"), 28, Color.white);
            body.alignment = TextAnchor.MiddleLeft;
            body.resizeTextForBestFit = true; body.resizeTextMinSize = 18; body.resizeTextMaxSize = 28;
            body.lineSpacing = 1.2f;
            SetBonusDungeonInfoRegion(body.rectTransform, .07f, .22f, .93f, .79f);

            var closeObject = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            var close = (RectTransform)closeObject.transform;
            close.SetParent(panel, false);
            SetBonusDungeonInfoRegion(close, .36f, .05f, .64f, .18f);
            var closeButton = closeObject.GetComponent<Button>();
            CreateBonusDungeonInfoText(close, "Label", After333Localization.T("common.ok"), 28, Color.white);
            NoticeTheme.Button(closeButton);
            closeButton.onClick.AddListener(CloseBonusDungeonInfo);
            if (UnityEngine.Application.isPlaying) closeObject.AddComponent<ButtonTouchSound>();
            _bonusDungeonInfoPopup = popupObject;
        }

        public void CloseBonusDungeonInfo()
        {
            if (_bonusDungeonInfoPopup == null) return;
            var popup = _bonusDungeonInfoPopup;
            _bonusDungeonInfoPopup = null;
            popup.SetActive(false);
            if (UnityEngine.Application.isPlaying) Destroy(popup);
            else DestroyImmediate(popup);
        }

        private static Text CreateBonusDungeonInfoText(RectTransform parent, string name, string content, int size, Color color)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rect = (RectTransform)textObject.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = textObject.GetComponent<Text>();
            NoticeTheme.Text(text, size);
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.color = color;
            text.supportRichText = false;
            return text;
        }

        private static void SetBonusDungeonInfoRegion(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom); rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
