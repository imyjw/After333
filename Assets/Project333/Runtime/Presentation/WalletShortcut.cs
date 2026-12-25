using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation
{
    // Start-screen wallet: a tap opens the shop, holding shows what the two icons
    // mean while the finger stays down (same "show while held" rule as card
    // previews). Added at runtime only; the authored wallet layout is unchanged.
    [DisallowMultipleComponent]
    public sealed class WalletShortcut : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
    {
        public const float HoldSeconds = 0.4f;
        private const string TooltipName = "WalletTooltip";

        private Func<string> _tooltipText;
        private Action _tap;
        private RectTransform _tooltip;
        private Text _tooltipLabel;
        private RectTransform _plus;
        private bool _pressed;
        private bool _tooltipShownThisPress;
        private float _pressedAt;

        public bool IsTooltipVisible => _tooltip != null && _tooltip.gameObject.activeSelf;
        public string TooltipLabel => _tooltipLabel == null ? string.Empty : _tooltipLabel.text;

        public static WalletShortcut Attach(RectTransform walletPanel, Func<string> tooltipText, Action tap)
        {
            if (walletPanel == null) return null;
            var shortcut = walletPanel.GetComponent<WalletShortcut>();
            if (shortcut == null) shortcut = walletPanel.gameObject.AddComponent<WalletShortcut>();
            shortcut._tooltipText = tooltipText;
            shortcut._tap = tap;
            shortcut.EnsureInputTarget();
            shortcut.EnsureTooltip();
            shortcut.HideTooltip();
            return shortcut;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _pressed = true;
            if (_plus != null) _plus.localScale = Vector3.one * .82f;
            _tooltipShownThisPress = false;
            _pressedAt = Time.unscaledTime;
        }

        public void OnPointerUp(PointerEventData eventData) => EndPress();
        public void OnPointerExit(PointerEventData eventData) => EndPress();

        public void OnPointerClick(PointerEventData eventData)
        {
            // A hold that revealed the names is not also a tap.
            if (_tooltipShownThisPress) return;
            _tap?.Invoke();
        }

        private void Update()
        {
            if (_pressed && !_tooltipShownThisPress && Time.unscaledTime - _pressedAt >= HoldSeconds)
            {
                ShowTooltip();
            }
        }

        private void OnDisable()
        {
            _pressed = false;
            if (_plus != null) _plus.localScale = Vector3.one;
            HideTooltip();
        }

        public void ShowTooltip()
        {
            EnsureTooltip();
            _tooltipShownThisPress = true;
            _tooltipLabel.text = _tooltipText?.Invoke() ?? string.Empty;
            _tooltip.gameObject.SetActive(true);
        }

        private void EndPress()
        {
            _pressed = false;
            if (_plus != null) _plus.localScale = Vector3.one;
            HideTooltip();
        }

        private void HideTooltip()
        {
            if (_tooltip != null) _tooltip.gameObject.SetActive(false);
        }

        public void StyleStartWallet(RectTransform values)
        {
            if (_plus != null) return;
            var panel = (RectTransform)transform;
            Startup.StartMenuStyle.Frame(GetComponent<Image>());
            // Reserve a trailing slot while keeping the original two currency columns.
            panel.sizeDelta += new Vector2(42f, 0);
            values.offsetMax -= new Vector2(42f, 0);
            var badge = Startup.StartMenuStyle.Decoration(panel, "ShopPlus", new Vector2(1, .5f),
                new Vector2(-33, 0), Vector2.one * 38, null, Color.white);
            PackOpening.CardPackRoundedUiSprites.ApplyRoundedFill(badge, new Color32(39, 90, 90, 255), true);
            _plus = badge.rectTransform;
            var center = Vector2.one * .5f;
            Startup.StartMenuStyle.Decoration(_plus, "Across", center, Vector2.zero,
                new Vector2(22, 5), null, Startup.StartMenuStyle.Gold);
            Startup.StartMenuStyle.Decoration(_plus, "Down", center, Vector2.zero,
                new Vector2(5, 22), null, Startup.StartMenuStyle.Gold);
        }

        private void EnsureInputTarget()
        {
            var image = GetComponent<Image>();
            if (image == null)
            {
                image = gameObject.AddComponent<Image>();
                image.color = new Color(0f, 0f, 0f, 0f);
            }

            image.raycastTarget = true;
            // The start wallet has its own sorting Canvas (see GlobalSettingsMenuController),
            // which needs its own raycaster. RequireComponent adds the Canvas if it is not there yet.
            var canvas = GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = Startup.AccountLoginGateView.SortingOrder - 1;
            }

            if (GetComponent<GraphicRaycaster>() == null)
            {
                gameObject.AddComponent<GraphicRaycaster>();
            }
        }

        private void EnsureTooltip()
        {
            if (_tooltip != null && _tooltipLabel != null) return;
            var existing = transform.Find(TooltipName) as RectTransform;
            if (existing == null)
            {
                var go = new GameObject(TooltipName, typeof(RectTransform), typeof(Image));
                existing = (RectTransform)go.transform;
                existing.SetParent(transform, false);
            }

            _tooltip = existing;
            _tooltip.anchorMin = new Vector2(0.5f, 0f);
            _tooltip.anchorMax = new Vector2(0.5f, 0f);
            _tooltip.pivot = new Vector2(0.5f, 1f);
            _tooltip.anchoredPosition = new Vector2(0f, -10f);
            _tooltip.sizeDelta = new Vector2(440f, 96f);
            NoticeTheme.Panel(_tooltip.GetComponent<Image>(), false);

            var label = _tooltip.Find("Label") as RectTransform;
            if (label == null)
            {
                label = (RectTransform)new GameObject("Label", typeof(RectTransform), typeof(Text)).transform;
                label.SetParent(_tooltip, false);
            }

            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.one;
            label.offsetMin = new Vector2(16f, 8f);
            label.offsetMax = new Vector2(-16f, -8f);
            _tooltipLabel = label.GetComponent<Text>();
            NoticeTheme.Text(_tooltipLabel, 24);
        }
    }
}
