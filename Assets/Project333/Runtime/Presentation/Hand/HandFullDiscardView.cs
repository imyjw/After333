using System.Collections.Generic;
using Project333.Runtime.Presentation.Cards;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Hand
{
    // A draw into a full hand discards the card (user 2026-12-18, CC-20261218-05). The card is shown face up for
    // both players (user decision), then burns away. Presentation only and non-blocking: it never waits for or
    // changes the battle state.
    public sealed class HandFullDiscardView : MonoBehaviour
    {
        public const float FadeInSeconds = 0.15f;
        public const float HoldSeconds = 1.0f;
        public const float BurnSeconds = 0.5f;
        public const float TotalSeconds = FadeInSeconds + HoldSeconds + BurnSeconds;
        private const int SortingOrder = 5100;
        // 30% larger than the first 225x300 (user 2026-12-19, CC-20261219-17).
        private static readonly Vector2 CardSize = new Vector2(293f, 390f);
        // Both players' discards show above the centre: the "your turn" banner covered the player's at 0.36.
        public const float AnchorY = 0.66f;
        private static readonly Color BurnColor = new Color(1f, 0.42f, 0.18f, 1f);
        private static readonly List<HandFullDiscardView> s_active = new List<HandFullDiscardView>();

        private CanvasGroup _group;
        private RectTransform _card;
        private Image _art;
        private Vector2 _basePosition;
        private float _elapsed;

        public string CardId { get; private set; }
        public bool IsLocalPlayer { get; private set; }
        public float Alpha => _group != null ? _group.alpha : 0f;
        public string LabelText { get; private set; }

        public static IReadOnlyList<HandFullDiscardView> Active
        {
            get
            {
                s_active.RemoveAll(view => view == null);
                return s_active;
            }
        }

        // Both players' discards appear above the centre of the screen (CC-20261219-17); the label says whose.
        // Several discards at once sit side by side.
        public static HandFullDiscardView Show(string cardId, bool isLocalPlayer)
        {
            if (string.IsNullOrWhiteSpace(cardId)) return null;
            var sameSide = 0;
            foreach (var shown in Active)
                sameSide++; // One shared spot now, so every card on screen counts.

            var root = new GameObject("HandFullDiscard_" + cardId, typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(CanvasGroup));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            var view = root.AddComponent<HandFullDiscardView>();
            view.Build(cardId, isLocalPlayer, sameSide);
            s_active.Add(view);
            return view;
        }

        private void Build(string cardId, bool isLocalPlayer, int sideIndex)
        {
            CardId = cardId;
            IsLocalPlayer = isLocalPlayer;
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.interactable = false;
            _group.blocksRaycasts = false;

            _card = new GameObject("Card", typeof(RectTransform)).GetComponent<RectTransform>();
            _card.SetParent(transform, false);
            var anchor = new Vector2(0.5f, AnchorY);
            _card.anchorMin = _card.anchorMax = anchor;
            _card.pivot = new Vector2(0.5f, 0.5f);
            _card.sizeDelta = CardSize;
            _basePosition = new Vector2((sideIndex % 3) * (CardSize.x + 24f) * (sideIndex % 2 == 0 ? 1f : -1f), 0f);
            _card.anchoredPosition = _basePosition;

            var artObject = new GameObject("Art", typeof(RectTransform), typeof(Image));
            var artRect = (RectTransform)artObject.transform;
            artRect.SetParent(_card, false);
            artRect.anchorMin = Vector2.zero;
            artRect.anchorMax = Vector2.one;
            artRect.offsetMin = artRect.offsetMax = Vector2.zero;
            _art = artObject.GetComponent<Image>();
            _art.preserveAspect = true;
            _art.raycastTarget = false;
            CardArtworkLibrary.TryGetArtwork(cardId, out var artwork);
            CardLocalizedFaceOverlay.Apply(_art, cardId, artwork);

            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text), typeof(Outline));
            var labelRect = (RectTransform)labelObject.transform;
            labelRect.SetParent(_card, false);
            labelRect.anchorMin = new Vector2(0.5f, 1f);
            labelRect.anchorMax = new Vector2(0.5f, 1f);
            labelRect.pivot = new Vector2(0.5f, 0f);
            labelRect.sizeDelta = new Vector2(520f, 40f);
            labelRect.anchoredPosition = new Vector2(0f, 8f);
            var label = labelObject.GetComponent<Text>();
            label.font = NoticeTheme.Font;
            label.fontSize = 26;
            label.alignment = TextAnchor.LowerCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.raycastTarget = false;
            label.color = new Color(1f, 0.86f, 0.62f, 1f);
            LabelText = After333Localization.T(isLocalPlayer ? "battle.hand_full_discarded" : "battle.hand_full_discarded_opponent");
            label.text = LabelText;
            var outline = labelObject.GetComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);
            Advance(0f);
        }

        private void Update() => Advance(Time.unscaledDeltaTime);

        // Fade in, hold, then turn ember-orange, rise and fade out.
        public void Advance(float deltaSeconds)
        {
            if (_group == null) return;
            _elapsed += Mathf.Max(0f, deltaSeconds);
            if (_elapsed >= TotalSeconds)
            {
                s_active.Remove(this);
                if (UnityEngine.Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }

            if (_elapsed < FadeInSeconds)
            {
                var p = _elapsed / FadeInSeconds;
                _group.alpha = p;
                _card.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, p);
                _card.anchoredPosition = _basePosition;
                _art.color = Color.white;
                return;
            }

            if (_elapsed < FadeInSeconds + HoldSeconds)
            {
                _group.alpha = 1f;
                _card.localScale = Vector3.one;
                _card.anchoredPosition = _basePosition;
                _art.color = Color.white;
                return;
            }

            var burn = (_elapsed - FadeInSeconds - HoldSeconds) / BurnSeconds;
            _art.color = Color.Lerp(Color.white, BurnColor, Mathf.Clamp01(burn * 2f));
            _group.alpha = 1f - burn;
            _card.localScale = Vector3.one * Mathf.Lerp(1f, 0.92f, burn);
            _card.anchoredPosition = _basePosition + new Vector2(0f, 30f * burn);
        }

        private void OnDestroy() => s_active.Remove(this);
    }
}
