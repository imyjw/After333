using System;
using System.Globalization;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Startup
{
    // Last operator notice from /server/status, kept on the device so it can still be
    // shown while the server is down for that maintenance (2026-12-08).
    public static class StartNoticeCache
    {
        private const string MessageKey = "Project333.StartNotice.Message";
        private const string EndsAtKey = "Project333.StartNotice.EndsAtUtc";

        public static void Apply(ServerNoticeDto notice)
        {
            var message = notice?.ResolvedMessage?.Trim();
            if (string.IsNullOrWhiteSpace(message))
            {
                Clear();
                return;
            }

            PlayerPrefs.SetString(Scoped(MessageKey), message);
            PlayerPrefs.SetString(Scoped(EndsAtKey), notice.ResolvedEndsAtUtc ?? string.Empty);
            PlayerPrefs.Save();
        }

        public static bool TryGetActive(DateTimeOffset nowUtc, out string message)
        {
            message = PlayerPrefs.GetString(Scoped(MessageKey), string.Empty);
            if (string.IsNullOrWhiteSpace(message)) return false;
            var endsText = PlayerPrefs.GetString(Scoped(EndsAtKey), string.Empty);
            if (!string.IsNullOrWhiteSpace(endsText) &&
                DateTimeOffset.TryParse(endsText, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var endsAt) &&
                endsAt <= nowUtc)
            {
                message = string.Empty;
                return false;
            }

            return true;
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Scoped(MessageKey));
            PlayerPrefs.DeleteKey(Scoped(EndsAtKey));
            PlayerPrefs.Save();
        }

        public static string MessagePlayerPrefsKey => Scoped(MessageKey);
        public static string EndsAtPlayerPrefsKey => Scoped(EndsAtKey);

        private static string Scoped(string key) => Project333ClientProfile.ToScopedPlayerPrefsKey(key);
    }

    // Top-centre notice strip on the start screen. It sits above the login gate so a
    // signed-out player sees it too; the close button hides one message for this run.
    [DisallowMultipleComponent]
    public sealed class StartNoticeBanner : MonoBehaviour
    {
        public const string ObjectName = "StartNoticeBannerCanvas";
        public const int SortingOrder = AccountLoginGateView.SortingOrder + 1;
        private static string _dismissedMessage = string.Empty;

        private Canvas _canvas;
        private Text _label;
        private Button _closeButton;
        private string _message = string.Empty;
        private bool _subscribedLanguageChanged;

        public bool IsShowing => _canvas != null && _canvas.enabled;
        public string Label => _label == null ? string.Empty : _label.text;

        private void OnEnable() => SubscribeLanguageChanged();
        private void OnDisable() => UnsubscribeLanguageChanged();
        private void OnDestroy() => UnsubscribeLanguageChanged();

        private void SubscribeLanguageChanged()
        {
            if (_subscribedLanguageChanged) return;
            After333Localization.LanguageChanged += HandleLanguageChanged;
            _subscribedLanguageChanged = true;
        }

        private void UnsubscribeLanguageChanged()
        {
            if (!_subscribedLanguageChanged) return;
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            _subscribedLanguageChanged = false;
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            if (_label != null && _canvas != null && _canvas.enabled && !string.IsNullOrWhiteSpace(_message))
            {
                _label.text = After333Localization.Tf("start.notice_banner_prefix", _message);
                FitNotice();
            }
        }

        public static StartNoticeBanner EnsureUnder(Transform parent)
        {
            if (parent == null) return null;
            var existing = parent.Find(ObjectName);
            var banner = existing != null ? existing.GetComponent<StartNoticeBanner>() : null;
            if (banner == null)
            {
                var root = existing != null ? existing.gameObject : new GameObject(ObjectName, typeof(RectTransform));
                root.transform.SetParent(parent, false);
                banner = root.AddComponent<StartNoticeBanner>();
            }

            banner.EnsureVisuals();
            return banner;
        }

        public void Show(string message)
        {
            EnsureVisuals();
            SubscribeLanguageChanged();
            _message = message ?? string.Empty;
            var visible = !string.IsNullOrWhiteSpace(_message) &&
                          !string.Equals(_message, _dismissedMessage, StringComparison.Ordinal);
            _label.text = visible ? After333Localization.Tf("start.notice_banner_prefix", _message) : string.Empty;
            _canvas.enabled = visible;
            if (visible) FitNotice();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (IsShowing && _label != null) FitNotice();
        }

        private void FitNotice()
        {
            var panel = (RectTransform)_label.transform.parent;
            float width = Mathf.Max(340, ((RectTransform)transform).rect.width - 244);
            panel.sizeDelta = new Vector2(Mathf.Min(width, Mathf.Clamp(_label.preferredWidth + 102, 700, 1320)), 76);
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(76, Mathf.Ceil(_label.preferredHeight) + 24));
        }

        public void Hide()
        {
            if (_canvas != null) _canvas.enabled = false;
        }

        public void Dismiss()
        {
            _dismissedMessage = _message;
            Hide();
        }

        private void EnsureVisuals()
        {
            if (_canvas != null && _label != null && _closeButton != null) return;
            var rect = (RectTransform)transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            _canvas = GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
            _canvas.overrideSorting = true;
            _canvas.sortingOrder = SortingOrder;
            _canvas.enabled = false;
            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            var panelRect = transform.Find("Panel") as RectTransform;
            if (panelRect == null)
            {
                panelRect = (RectTransform)new GameObject("Panel", typeof(RectTransform), typeof(Image)).transform;
                panelRect.SetParent(transform, false);
            }

            // Between the account card (left, 32+560) and the wallet/gift/gear row (right).
            panelRect.anchorMin = new Vector2(0.5f, 1f);
            panelRect.anchorMax = new Vector2(0.5f, 1f);
            panelRect.pivot = new Vector2(0.5f, 1f);
            panelRect.anchoredPosition = new Vector2(0f, -28f);
            panelRect.sizeDelta = new Vector2(700f, 76f);
            var panel = panelRect.GetComponent<Image>();
            NoticeTheme.Panel(panel, true);
            panel.color = new Color(0.16f, 0.1f, 0.03f, 0.92f);

            var labelRect = panelRect.Find("Label") as RectTransform;
            if (labelRect == null)
            {
                labelRect = (RectTransform)new GameObject("Label", typeof(RectTransform), typeof(Text)).transform;
                labelRect.SetParent(panelRect, false);
            }

            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(20f, 6f);
            labelRect.offsetMax = new Vector2(-76f, -6f);
            _label = labelRect.GetComponent<Text>();
            NoticeTheme.Text(_label, 24);
            _label.color = new Color(1f, 0.9f, 0.62f, 1f);
            _label.alignment = TextAnchor.MiddleLeft;
            _label.supportRichText = false;
            _label.resizeTextForBestFit = false;
            _label.horizontalOverflow = HorizontalWrapMode.Wrap;
            _label.verticalOverflow = VerticalWrapMode.Overflow;

            var closeRect = panelRect.Find("CloseButton") as RectTransform;
            if (closeRect == null)
            {
                closeRect = (RectTransform)new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button)).transform;
                closeRect.SetParent(panelRect, false);
                var closeLabel = (RectTransform)new GameObject("Label", typeof(RectTransform), typeof(Text)).transform;
                closeLabel.SetParent(closeRect, false);
                closeLabel.anchorMin = Vector2.zero;
                closeLabel.anchorMax = Vector2.one;
                closeLabel.offsetMin = Vector2.zero;
                closeLabel.offsetMax = Vector2.zero;
                var x = closeLabel.GetComponent<Text>();
                NoticeTheme.Text(x, 26);
                x.text = "X";
            }

            closeRect.anchorMin = new Vector2(1f, 0.5f);
            closeRect.anchorMax = new Vector2(1f, 0.5f);
            closeRect.pivot = new Vector2(1f, 0.5f);
            closeRect.anchoredPosition = new Vector2(-8f, 0f);
            closeRect.sizeDelta = new Vector2(60f, 60f);
            closeRect.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.08f);
            _closeButton = closeRect.GetComponent<Button>();
            _closeButton.onClick.RemoveListener(Dismiss);
            _closeButton.onClick.AddListener(Dismiss);
        }
    }
}
