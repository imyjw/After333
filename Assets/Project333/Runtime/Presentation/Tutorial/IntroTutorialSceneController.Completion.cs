using Project333.Runtime.Application.Tutorial;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Tutorial
{
    public sealed partial class IntroTutorialSceneController
    {
        public const string CompletionOverlayName = "IntroCompletionOverlay";
        public const string CompletionGiftPanelName = "NewMasterGiftPanel";
        public const string CompletionStartButtonName = "ToStartButton";
        public const string CompletionLearnMoreButtonName = "LearnMoreButton";

        private const string TicketIconPath = "Project333/UI/ServerTicketIcon128";
        private const string GoldIconPath = "Project333/UI/ServerGoldIcon128";
        private const string StardustIconPath = "Project333/UI/StardustIcon128";

        private GameObject _completionOverlay;
        private GameObject _completionGiftPanel;
        private Image _completionPortrait;
        private Button _completionStartButton;
        private Button _completionLearnMoreButton;

        private void ShowCompletionOverlay()
        {
            if (_completionShown) return;
            _completionShown = true;

            _spotlightView?.Clear();
            _pointerView?.HideImmediate();
            CancelPracticePreviews();
            RefreshDialogueUi();

            BuildCompletionOverlayIfNeeded();
            var showGift = _session != null && _session.HasUnclaimedGift;
            if (_completionGiftPanel != null) _completionGiftPanel.SetActive(showGift);

            var panel = _completionOverlay.transform.Find("CompletionPanel") as RectTransform;
            if (panel != null)
            {
                // Adjust panel vertical framing nicely whether the conditional gift panel is shown or hidden.
                PlaceRect(panel, showGift ? new Vector2(0.18f, 0.08f) : new Vector2(0.22f, 0.16f),
                    showGift ? new Vector2(0.82f, 0.92f) : new Vector2(0.78f, 0.84f));
            }

            _completionOverlay.SetActive(true);
            RefreshGuidePortrait();
        }

        private void BuildCompletionOverlayIfNeeded()
        {
            if (_completionOverlay != null || _safeRoot == null) return;

            var shade = CreateRect(_safeRoot, CompletionOverlayName, Vector2.zero, Vector2.one);
            var shadeImg = shade.gameObject.AddComponent<Image>();
            shadeImg.color = new Color(0.015f, 0.02f, 0.04f, 0.82f);
            shadeImg.raycastTarget = true;
            _completionOverlay = shade.gameObject;

            var showGift = _session != null && _session.HasUnclaimedGift;
            var panel = CreateRect(shade, "CompletionPanel", new Vector2(0.18f, 0.08f), new Vector2(0.82f, 0.92f));
            NoticeTheme.Panel(panel.gameObject.AddComponent<Image>(), false);

            var title = CreateLabel(panel, "Title", "첫 승리!", 46, GoldColor, TextAnchor.MiddleCenter);
            PlaceRect(title.rectTransform, new Vector2(0.06f, 0.84f), new Vector2(0.94f, 0.96f));
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 28;
            title.resizeTextMaxSize = 46;

            // Animated 개방 방주 portrait
            var portraitRect = CreateRect(panel, "ArkPortrait", new Vector2(0.36f, showGift ? 0.56f : 0.45f), new Vector2(0.64f, 0.83f));
            _completionPortrait = portraitRect.gameObject.AddComponent<Image>();
            _completionPortrait.preserveAspect = true;
            _completionPortrait.raycastTarget = false;
            var frames = EnsureValidGuideIdleFrames();
            if (frames.Length > 0) _completionPortrait.sprite = frames[0];

            var subtitle = CreateLabel(panel, "Subtitle", "첫 전투 연습을 완료했습니다.", 28, DialogueTextColor, TextAnchor.MiddleCenter);
            PlaceRect(subtitle.rectTransform, new Vector2(0.06f, showGift ? 0.47f : 0.30f), new Vector2(0.94f, showGift ? 0.56f : 0.43f));
            subtitle.resizeTextForBestFit = true;
            subtitle.resizeTextMinSize = 20;
            subtitle.resizeTextMaxSize = 28;

            // Conditional New Master Gift block (purely informational; never grants or claims).
            var giftPanel = CreateRect(panel, CompletionGiftPanelName, new Vector2(0.07f, 0.19f), new Vector2(0.93f, 0.46f));
            var giftBg = giftPanel.gameObject.AddComponent<Image>();
            giftBg.color = new Color(0.07f, 0.11f, 0.17f, 0.92f);
            giftBg.raycastTarget = false;
            _completionGiftPanel = giftPanel.gameObject;

            var giftTitle = CreateLabel(giftPanel, "GiftTitle", "신규 마스터 기프트", 24, GoldColor, TextAnchor.MiddleCenter);
            PlaceRect(giftTitle.rectTransform, new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.95f));
            giftTitle.resizeTextForBestFit = true;
            giftTitle.resizeTextMinSize = 18;
            giftTitle.resizeTextMaxSize = 24;

            BuildGiftItemChip(giftPanel, "TicketGift", TicketIconPath, "게임 티켓 3장", 0.03f, 0.33f);
            BuildGiftItemChip(giftPanel, "GoldGift", GoldIconPath, "골드 333", 0.35f, 0.65f);
            BuildGiftItemChip(giftPanel, "StardustGift", StardustIconPath, "별의 조각 3개", 0.67f, 0.97f);

            var giftNote = CreateLabel(giftPanel, "GiftNote", "선물함에서 받을 수 있습니다.", 20, new Color(0.78f, 0.86f, 0.93f, 1f), TextAnchor.MiddleCenter);
            PlaceRect(giftNote.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.26f));
            giftNote.resizeTextForBestFit = true;
            giftNote.resizeTextMinSize = 15;
            giftNote.resizeTextMaxSize = 20;

            // Two bottom navigation buttons
            _completionStartButton = CreateButton(
                panel,
                CompletionStartButtonName,
                "시작 화면으로",
                () => CompleteAndExit(IntroTutorialDestination.StartScene),
                27);
            PlaceRect((RectTransform)_completionStartButton.transform, new Vector2(0.08f, 0.05f), new Vector2(0.48f, 0.16f));

            _completionLearnMoreButton = CreateButton(
                panel,
                CompletionLearnMoreButtonName,
                "더 자세히 배우기",
                () => CompleteAndExit(IntroTutorialDestination.DetailedTutorialSelection),
                27);
            PlaceRect((RectTransform)_completionLearnMoreButton.transform, new Vector2(0.52f, 0.05f), new Vector2(0.92f, 0.16f));

            foreach (var btn in new[] { _completionStartButton, _completionLearnMoreButton })
            {
                var lbl = btn.GetComponentInChildren<Text>();
                if (lbl == null) continue;
                lbl.resizeTextForBestFit = true;
                lbl.resizeTextMinSize = 18;
                lbl.resizeTextMaxSize = 27;
            }
        }

        private static void BuildGiftItemChip(RectTransform parent, string name, string iconPath, string text, float x0, float x1)
        {
            var chip = CreateRect(parent, name, new Vector2(x0, 0.28f), new Vector2(x1, 0.70f));
            var bg = chip.gameObject.AddComponent<Image>();
            bg.color = new Color(0.11f, 0.17f, 0.25f, 0.88f);
            bg.raycastTarget = false;

            var iconRect = CreateRect(chip, "Icon", new Vector2(0.06f, 0.14f), new Vector2(0.32f, 0.86f));
            var icon = iconRect.gameObject.AddComponent<Image>();
            icon.sprite = Resources.Load<Sprite>(iconPath);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = icon.sprite != null;

            var label = CreateLabel(chip, "Label", text, 21, Color.white, TextAnchor.MiddleLeft);
            PlaceRect(label.rectTransform, new Vector2(0.34f, 0.08f), new Vector2(0.96f, 0.92f));
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = 21;
        }
    }
}
