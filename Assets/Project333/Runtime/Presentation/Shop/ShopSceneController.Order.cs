using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Shop
{
    public sealed partial class ShopSceneController
    {
        private RectTransform _purchaseShade;
        private Text _orderTitle, _orderUnit, _orderCount, _orderCost, _orderBalance, _packBadge;
        private Image _orderArt;
        private Button _less, _more, _maximum, _confirm, _cancel;
        private PurchaseQuote _order;
        private int _quantity;
        public bool IsPurchaseDialogOpen => _purchaseShade != null && _purchaseShade.gameObject.activeSelf;

        private void OpenOrder(Product product)
        {
            if (IsTutorialShopMode)
            {
                if (product == Product.CardPack) HandleTutorialCardPackPurchase();
                return;
            }
            if (IsInteractionLocked || RewardedAdIsActive || !AccountSessionState.IsAuthenticated ||
                (product == Product.CardPack && !string.IsNullOrEmpty(UnreadPackId))) return;
            var quote = GetPurchaseQuote(product);
            if (quote.Maximum < 1)
            {
                var key = product == Product.Ticket ? "shop.ticket_no_gold" :
                    product == Product.CardPack ? "shop.pack_no_gold" : "shop.stardust_no_gold";
                SetStatus(After333Localization.Tf(key, quote.UnitGold));
                return;
            }
            if (_purchaseShade == null) BuildOrderDialog();
            _order = quote;
            _quantity = 1;
            _purchaseShade.SetAsLastSibling();
            _purchaseShade.gameObject.SetActive(true);
            SetStatus(string.Empty);
            RefreshUi();
        }

        public void ClosePurchaseDialog()
        {
            if (!IsPurchaseDialogOpen) return;
            HideOrder();
            RefreshUi();
        }

        private void HideOrder()
        {
            if (_purchaseShade != null) _purchaseShade.gameObject.SetActive(false);
            _order = default;
        }

        private void ConfirmOrder()
        {
            if (!IsPurchaseDialogOpen) return;
            var quote = _order;
            HideOrder();
            if (TryPurchase(quote, _quantity))
                GoldSound.Play();
            else
                SetStatus(After333Localization.T("shop.order_changed"));
            RefreshUi();
        }

        private void ChangeQuantity(int value)
        {
            if (!IsPurchaseDialogOpen) return;
            _quantity = Mathf.Clamp(value, 1, _order.Maximum);
            RenderOrder();
        }

        private void RenderOrder()
        {
            if (!IsPurchaseDialogOpen) return;
            var current = GetPurchaseQuote(_order.Item);
            if (!_order.IsCurrent(current) || current.Maximum < _quantity || !AccountSessionState.IsAuthenticated)
            {
                HideOrder();
                SetStatus(After333Localization.T("shop.order_changed"));
                return;
            }
            _order = current;
            _order.TryCalculate(_quantity, out var cost, out var after);
            bool pack = _order.Item == Product.CardPack, ticket = _order.Item == Product.Ticket;
            _orderArt.sprite = (pack ? CardPackArtworkImage : ticket ? TicketArtworkImage : StardustArtworkImage)?.sprite;
            _orderArt.enabled = _orderArt.sprite != null;
            _orderTitle.text = After333Localization.T(pack ? "shop.buy_pack" : ticket ? "shop.buy_ticket" : "shop.buy_stardust");
            _orderUnit.text = After333Localization.Tf("shop.order_unit", _order.UnitGold.ToString("N0"));
            _orderCount.text = _quantity.ToString();
            _orderCost.text = After333Localization.Tf("shop.order_cost", cost.ToString("N0"));
            _orderBalance.text = After333Localization.Tf("shop.order_balance", _order.Balance.ToString("N0"), after.ToString("N0"));
            _less.interactable = _quantity > 1;
            _more.interactable = _maximum.interactable = _quantity < _order.Maximum;
            _maximum.GetComponentInChildren<Text>().text = After333Localization.T("shop.order_max");
            _cancel.GetComponentInChildren<Text>().text = After333Localization.T("common.cancel");
            _confirm.GetComponentInChildren<Text>().text = After333Localization.T("shop.order_confirm");
            SyncButtonLabelColor(_less, _less.GetComponentInChildren<Text>());
            SyncButtonLabelColor(_more, _more.GetComponentInChildren<Text>());
            SyncButtonLabelColor(_maximum, _maximum.GetComponentInChildren<Text>());
        }

        private void BuildOrderDialog()
        {
            _purchaseShade = Rect("PurchaseDialog", (RectTransform)transform, Vector2.zero, Vector2.one);
            _purchaseShade.gameObject.AddComponent<Image>().color = new Color(0,0,0,.70f);
            var panel = Rect("Order", _purchaseShade, Vector2.one * .5f, Vector2.one * .5f);
            panel.sizeDelta = new Vector2(760,580);
            ApplyFlatPanelImage(panel.gameObject.AddComponent<Image>());
            panel.GetComponent<Image>().raycastTarget = true;
            _orderArt = Rect("Product", panel, new Vector2(.16f,.72f), new Vector2(.37f,.96f)).gameObject.AddComponent<Image>();
            _orderArt.preserveAspect = true;
            _orderTitle = Label("Title", 40, .37f,.83f,.86f,.94f,ShopTitleColor);
            _orderUnit = Label("Unit", 25, .37f,.73f,.86f,.82f,ShopBodyColor);
            _less = Action("Less", "-", .08f,.51f,.23f,.67f, () => ChangeQuantity(_quantity - 1));
            _orderCount = Label("Quantity", 46, .24f,.51f,.50f,.67f, Color.white);
            _more = Action("More", "+", .51f,.51f,.66f,.67f, () => ChangeQuantity(_quantity + 1));
            _maximum = Action("Maximum", "", .69f,.51f,.92f,.67f, () => ChangeQuantity(_order.Maximum));
            _orderCost = Label("Total", 34, .05f,.36f,.95f,.47f,new Color32(255,212,123,255));
            _orderBalance = Label("Balance", 26, .05f,.26f,.95f,.35f,ShopBodyColor);
            _cancel = Action("Cancel", "", .08f,.065f,.48f,.215f, ClosePurchaseDialog);
            _confirm = Action("Confirm", "", .52f,.065f,.92f,.215f, ConfirmOrder);

            Text Label(string name, int size, float x, float y, float right, float top, Color color)
            {
                var text = ProductText(name,panel,"",size,new Vector2(x,y),new Vector2(right,top),color);
                StyleShopText(text,size,15,color,TextAnchor.MiddleCenter);
                text.raycastTarget = false;
                return text;
            }

            Button Action(string name, string caption, float x, float y, float right, float top, UnityEngine.Events.UnityAction click)
            {
                var rect = Rect(name,panel,new Vector2(x,y),new Vector2(right,top));
                rect.gameObject.AddComponent<Image>();
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = rect.GetComponent<Image>();
                ApplyFlatButtonStyle(button,name == "Confirm" ? ShopPaidButtonNormalColor : ShopHeaderButtonNormalColor,
                    ShopPaidButtonHighlightedColor,ShopPaidButtonPressedColor);
                var text = ProductText("Label",rect,caption,30,Vector2.zero,Vector2.one,Color.white);
                StyleShopText(text,30,16,Color.white,TextAnchor.MiddleCenter);
                if (name != "Confirm")
                    rect.gameObject.AddComponent<ButtonTouchSound>();
                button.onClick.AddListener(click);
                return button;
            }
        }

        private void RefreshPackBadge(int owned)
        {
            if (_packBadge == null)
            {
                var root = Rect("PackCountBadge", (RectTransform)_openCardPacksButton.transform, Vector2.one, Vector2.one);
                root.sizeDelta = new Vector2(48, 28);
                // The settings button uses a separate canvas and stays full-size at 4:3.
                root.pivot = new Vector2(1f, .5f);
                root.anchoredPosition = new Vector2(-4f, 2f);
                var badgeLayout = root.gameObject.AddComponent<LayoutElement>();
                badgeLayout.ignoreLayout = true;
                var image = root.gameObject.AddComponent<Image>();
                var badgeSprite = LoadShopSprite(ShopPackBadgeResourcePath);
                if (badgeSprite != null)
                {
                    image.sprite = badgeSprite;
                    image.type = Image.Type.Sliced;
                    image.color = Color.white;
                }
                else
                {
                    image.color = new Color32(155, 43, 36, 255);
                }
                image.raycastTarget = false;
                _packBadge = ProductText("Count", root, "", 20, new Vector2(.10f, .06f), new Vector2(.90f, .94f), new Color32(0xFF, 0xF7, 0xE4, 0xFF));
                StyleShopText(_packBadge, 20, 11, new Color32(0xFF, 0xF7, 0xE4, 0xFF), TextAnchor.MiddleCenter);
                _packBadge.raycastTarget = false;
                var shadow = _packBadge.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.10f, 0.04f, 0.03f, 0.85f);
                shadow.effectDistance = new Vector2(1f, -1.5f);
            }
            _packBadge.transform.parent.SetAsLastSibling();
            _packBadge.transform.parent.gameObject.SetActive(owned > 0);
            _packBadge.text = owned.ToString();
        }
    }
}
