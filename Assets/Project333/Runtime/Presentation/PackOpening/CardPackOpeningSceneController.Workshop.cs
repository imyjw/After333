using System;
using System.Collections;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.PackOpening
{
    public sealed partial class CardPackOpeningSceneController
    {
        private CardPackAltarPhase _lastPhase;
        private bool _lastFlipped, _pendingOpening;
        private Button _oddsButton;
        private RectTransform _dialog;
        private Text _dialogTitle, _dialogBody, _quantityLabel;
        private Button _less, _more, _maximum, _accept, _dismiss;
        private int _quantity;
        private string _dialogPack;
        private bool _choosingQuantity;
        private bool InputBlocked => _isBusy || _pendingOpening || _dialog != null;
        private int QuantityLimit => Math.Min(GetOwnedCount(_dialogPack), ServerPackOpeningClient.MaxBatchOpenCount);
        private bool HasUnresolvedOpening() => !IsTutorialPackOpeningMode && _customOpenerForTests == null &&
            AccountSessionState.IsAuthenticated && PendingAccountOperation.HasPending(AccountServerUrl, ServerPackOpeningClient.OperationType);

        private void ResetResultChrome()
        {
            _runningSurplusGold = 0;
            UpdateSurplusRunningText();
            SetStatus(string.Empty);
        }

        private void BuildWorkshop(RectTransform altarPanel)
        {
            _altarView.PreviewRequested += (owner, id) =>
            {
                if (!IsTutorialPackOpeningMode && _cards.TryGetValue(id, out var card))
                    DeckCardPreviewOverlay.ShowFor(owner, id, null, _titleText.font, definition: card.ToDefinition());
            };
            _altarView.GoldOrigin += origin =>
            {
                if (isActiveAndEnabled && UnityEngine.Application.isPlaying && !IsTutorialPackOpeningMode)
                    StartCoroutine(FlyCoin(origin.position));
            };
            _oddsButton = MakeButton("PackOdds", altarPanel, .87f, .875f, .955f, .975f, "i", () => ShowDialog(false));
            var infoRect = _oddsButton.GetComponent<RectTransform>();
            infoRect.anchorMin = infoRect.anchorMax = new Vector2(.9f, .92f);
            infoRect.sizeDelta = new Vector2(64f,64f);
            CardPackRoundedUiSprites.ApplyRoundedFill(_oddsButton.image, new Color(.08f,.21f,.23f,.98f), pill: true);
            CardPackRoundedUiSprites.EnsureRoundedBorder(infoRect,"InfoBorder",new Color(.91f,.75f,.46f));
            _oddsButton.GetComponentInChildren<Text>().fontSize = 38;
            _oddsButton.gameObject.SetActive(false);
            StylePackButton(_massOpenButton);
            StylePackButton(_flipAllButton);
            StylePackButton(_confirmButton, true);
        }

        internal static void StylePackButton(Button button, bool green = false, bool brown = false)
        {
            var image = button.GetComponent<Image>();
            button.targetGraphic = image;
            if (brown)
                StyleBrightPanel(image, true, 1f);
            else
            {
                image.sprite = Resources.Load<Sprite>("Project333/UI/Shop/" + (green ? "MerchantAd" : "MerchantBuy"));
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }
            var colors = ColorBlock.defaultColorBlock;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(.72f, .72f, .72f);
            colors.disabledColor = new Color(.55f, .55f, .55f);
            button.colors = colors;
            var text = button.GetComponentInChildren<Text>(true);
            text.color = Color.white;
            text.raycastTarget = false;
            if (!text.TryGetComponent<Shadow>(out _)) text.gameObject.AddComponent<Shadow>();
        }

        private static Button MakeButton(string name, Transform parent, float left, float bottom, float right, float top,
            string label, UnityEngine.Events.UnityAction onClick, bool green = false, bool brown = false)
        {
            var rect = CreateRect(name, parent, new Vector2(left, bottom), new Vector2(right, top));
            rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            CreateText("Label", rect, label, 28, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Color.white);
            StylePackButton(button, green, brown);
            button.onClick.AddListener(onClick);
            return button;
        }

        private void ShowDialog(bool quantity)
        {
            if (!CanInteractWithShelf || IsTutorialPackOpeningMode || _altarView.Phase != CardPackAltarPhase.Staged) return;
            _dialogPack = StagedPackId;
            _choosingQuantity = quantity;
            _quantity = QuantityLimit;
            _dialog = CreateRect("PackDialog", _safeRoot, Vector2.zero, Vector2.one);
            _dialog.gameObject.AddComponent<Image>().color = new Color(.02f,.01f,.04f,.76f);
            var panel = CreateRect("Panel", _dialog, Vector2.one * .5f, Vector2.one * .5f);
            panel.sizeDelta = new Vector2(740, quantity ? 450 : 370);
            StyleBrightPanel(panel.gameObject.AddComponent<Image>(), true, 1f);
            _dialogTitle = CreateText("Heading", panel, "", 34, TextAnchor.MiddleCenter,
                new Vector2(.03f,.76f), new Vector2(.97f,.97f), new Color(1f,.86f,.52f));
            _dialogBody = CreateText("Details", panel, "", 26, TextAnchor.MiddleCenter,
                new Vector2(.03f,quantity ? .55f : .35f), new Vector2(.97f,.76f), Color.white);
            _dialogBody.supportRichText = true;
            if (quantity)
            {
                _less = MakeButton("Minus", panel,.13f,.34f,.26f,.51f,"−", () => ChangeQuantity(-1), brown: true);
                _quantityLabel = CreateText("Quantity", panel,"",38,TextAnchor.MiddleCenter,
                    new Vector2(.27f,.34f), new Vector2(.51f,.51f), Color.white);
                _more = MakeButton("Plus", panel,.52f,.34f,.65f,.51f,"+", () => ChangeQuantity(1), brown: true);
                _maximum = MakeButton("Maximum", panel,.68f,.34f,.87f,.51f,"MAX", () => ChangeQuantity(QuantityLimit));
                _accept = MakeButton("ConfirmBatch", panel,.52f,.08f,.89f,.26f,"", ConfirmBatch, true);
            }
            _dismiss = MakeButton("Dismiss", panel,quantity ? .11f : .32f,.08f,quantity ? .48f : .68f,.26f,"",DismissDialog,false,quantity);
            RefreshDialog();
            RefreshBottomActionButtons();
        }

        private void ChangeQuantity(int delta)
        {
            _quantity = Mathf.Clamp(_quantity + delta, 1, QuantityLimit);
            RefreshDialog();
        }

        private void RefreshDialog()
        {
            if (_dialog == null) return;
            var pack = CardPackVisualCatalog.Resolve(_dialogPack);
            _dismiss.GetComponentInChildren<Text>().text = After333Localization.T(_choosingQuantity ? "common.cancel" : "common.close");
            if (!_choosingQuantity)
            {
                _dialogTitle.text = After333Localization.T("pack.odds");
                _dialogBody.text = After333Localization.T("shop.product_pack_odds_line1") + "\n" +
                    After333Localization.T("shop.product_pack_odds_line2");
                return;
            }
            _dialogTitle.text = pack.DisplayName;
            _dialogBody.text = After333Localization.Tf("pack.quantity_details", GetOwnedCount(_dialogPack), _quantity * EconomyConfigState.CardPackCardCount);
            _quantityLabel.text = _quantity.ToString();
            _less.interactable = _quantity > 1;
            _more.interactable = _maximum.interactable = _quantity < QuantityLimit;
            _accept.GetComponentInChildren<Text>().text = After333Localization.Tf("pack.confirm_quantity", _quantity);
        }

        private void DismissDialog()
        {
            if (_dialog == null) return;
            var previous = _dialog.gameObject;
            _dialog = null;
            previous.SetActive(false);
            if (UnityEngine.Application.isPlaying) Destroy(previous);
            else DestroyImmediate(previous);
            RefreshBottomActionButtons();
        }

        private async void ConfirmBatch()
        {
            if (_dialog == null || !_choosingQuantity) return;
            DismissDialog();
            if (!CanInteractWithShelf || _altarView.Phase != CardPackAltarPhase.Staged ||
                StagedPackId != _dialogPack || _quantity < 1 || _quantity > QuantityLimit) return;
            if (_customOpenerForTests == null && (_displayOwner != AccountSessionState.AccountId ||
                _displayToken != AccountSessionState.SessionToken || _displayUrl != AccountServerUrl)) return;
            await ExecuteAuthoritativeOpenAsync(_dialogPack, _quantity, isBatch: true);
        }

        private int _pulse;
        private IEnumerator FlyCoin(Vector3 start)
        {
            var icon = _walletHostText.transform.Find("ServerGoldIcon")?.GetComponent<Image>();
            if (icon == null || !icon.isActiveAndEnabled) yield break;
            var owner = _displayOwner;
            var coin = CreateRect("ConversionCoin", _safeRoot, Vector2.zero, Vector2.zero);
            coin.sizeDelta = Vector2.one * 46f;
            var image = coin.gameObject.AddComponent<Image>();
            image.sprite = icon.sprite;
            image.raycastTarget = false;
            for (float t = 0; t < 1f && icon != null && owner == _displayOwner; t += Time.unscaledDeltaTime / .5f)
            {
                coin.position = Vector3.Lerp(start, icon.transform.position, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * Screen.height * .09f);
                yield return null;
            }
            Destroy(coin.gameObject);
            if (owner != _displayOwner) yield break;
            var pulse = ++_pulse;
            for (float t = 0; t < 1f && icon != null && pulse == _pulse; t += Time.unscaledDeltaTime / .22f)
            {
                icon.transform.localScale = Vector3.one * (1f + .2f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            if (icon != null && pulse == _pulse) icon.transform.localScale = Vector3.one;
        }
    }
}
