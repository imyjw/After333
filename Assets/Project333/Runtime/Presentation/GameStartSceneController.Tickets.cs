using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Startup
{
    public sealed partial class GameStartSceneController
    {
        private RectTransform _ticketDialog;
        private Text _ticketTitle, _ticketBalance, _ticketHint, _shopAction, _dailyAction, _closeAction;
        public bool IsTicketDialogOpen => _ticketDialog != null && _ticketDialog.gameObject.activeSelf;

        // Only the new-run ticket check may be bypassed for viewing the help dialog.
        private bool CanExplainTicketShortage =>
            CanLeaveForBattleAutoReturn && AccountSessionState.Tickets < _ticketCost &&
            ShouldShowStartButtonTicketCost();

        public void CloseTicketDialog()
        {
            if (_ticketDialog != null) _ticketDialog.gameObject.SetActive(false);
        }

        private void ShowTicketDialog()
        {
            if (!CanExplainTicketShortage) return;
            if (_ticketDialog == null)
            {
                _ticketDialog = new GameObject("TicketDialog", typeof(RectTransform), typeof(Canvas),
                    typeof(GraphicRaycaster), typeof(Image)).GetComponent<RectTransform>();
                _ticketDialog.SetParent(transform, false);
                _ticketDialog.anchorMin = Vector2.zero;
                _ticketDialog.anchorMax = Vector2.one;
                _ticketDialog.offsetMin = _ticketDialog.offsetMax = Vector2.zero;
                var canvas = _ticketDialog.GetComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = 30001;
                _ticketDialog.GetComponent<Image>().color = new Color(0, 0, 0, .65f);

                var panel = StartMenuStyle.Decoration(_ticketDialog, "Panel", Vector2.one * .5f,
                    Vector2.zero, new Vector2(840, 410), null, Color.white);
                StartMenuStyle.Frame(panel);
                panel.color = new Color32(20, 28, 46, 255);
                panel.raycastTarget = true;

                _ticketTitle = DialogLabel(panel.transform, "Title", 135, 36);
                _ticketTitle.fontStyle = FontStyle.Bold;
                _ticketTitle.color = StartMenuStyle.Gold;
                _ticketBalance = DialogLabel(panel.transform, "Balance", 68, 28);
                _ticketHint = DialogLabel(panel.transform, "Hint", -18, 26);
                _ticketHint.lineSpacing = 1.23f;
                _shopAction = DialogAction(panel.transform, "Shop", -260, () => GoFromTicketDialog(OpenShopSceneFromUi));
                _dailyAction = DialogAction(panel.transform, "Daily", 0, () => GoFromTicketDialog(OpenDailyDungeonFromUi));
                _closeAction = DialogAction(panel.transform, "Close", 260, CloseTicketDialog);
            }

            _ticketDialog.gameObject.SetActive(true);
            RefreshTicketDialog();
        }

        private void GoFromTicketDialog(UnityAction navigate)
        {
            if (!IsTicketDialogOpen) return;
            CloseTicketDialog();
            if (CanExplainTicketShortage) navigate();
        }

        private void RefreshTicketDialog()
        {
            if (!IsTicketDialogOpen) return;
            if (!CanExplainTicketShortage)
            {
                CloseTicketDialog();
                return;
            }

            _ticketTitle.text = After333Localization.T("start.shortage_title");
            _ticketBalance.text = After333Localization.Tf("start.shortage_balance", AccountSessionState.Tickets, _ticketCost);
            _ticketHint.text = After333Localization.T("start.shortage_hint");
            _shopAction.text = After333Localization.T("start.shortage_shop");
            _dailyAction.text = After333Localization.T("start.daily_dungeon");
            _closeAction.text = After333Localization.T("common.close");
        }

        private static Text DialogLabel(Transform parent, string name, float y, int size)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(parent, false);
            label.rectTransform.anchoredPosition = new Vector2(0, y);
            label.rectTransform.sizeDelta = new Vector2(780, 88);
            NoticeTheme.Text(label, size);
            return label;
        }

        private static Text DialogAction(Transform parent, string name, float x, UnityAction action)
        {
            var plate = StartMenuStyle.Decoration(parent, name, Vector2.one * .5f,
                new Vector2(x, -127), new Vector2(238, 86), null, Color.white);
            StartMenuStyle.Frame(plate);
            plate.color = x < 0 ? new Color32(36, 79, 113, 255) : new Color32(40, 52, 77, 255);
            plate.raycastTarget = true;
            var button = plate.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            StartMenuStyle.PressTint(button);
            button.onClick.AddListener(action);
            var label = DialogLabel(plate.transform, "Label", 0, 27);
            label.rectTransform.sizeDelta = new Vector2(224, 76);
            label.fontStyle = FontStyle.Bold;
            return label;
        }
    }
}
