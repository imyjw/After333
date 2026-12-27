using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Presentation.Localization;
using TMPro;
using UnityEngine;

namespace Project333.Runtime.Presentation.Battle
{
    // Retains the authored scene references while replacing the old small outcome text.
    public sealed class BattleOutcomeTextView : MonoBehaviour
    {
        [SerializeField] private BattleBootstrapper _battleBootstrapper;
        [SerializeField] private TMP_Text _text;

        private BattleOutcomeBannerView _banner;
        private bool _isBannerShowing;
        private string _shownOutcome;
        private BattleState _shownOutcomeState;
        private GameLanguage _shownLanguage;

        internal int FormatCount { get; private set; }

        private void Awake()
        {
            ClearLegacyText();
        }

        private void LateUpdate()
        {
            Refresh();
        }

        [ContextMenu("Refresh")]
        public void Refresh()
        {
            ClearLegacyText();
            var state = _battleBootstrapper == null ? null : _battleBootstrapper.CurrentBattleState;
            if (state == null || !state.IsEnded)
            {
                if (_isBannerShowing)
                {
                    _banner?.Hide();
                    _isBannerShowing = false;
                    _shownOutcome = null;
                    _shownOutcomeState = null;
                }

                return;
            }

            // Finish lethal reactions and every already accepted card reveal before covering the center.
            if (_battleBootstrapper.IsBusy || _battleBootstrapper.IsOpponentPlayedCardRevealPending) return;

            var currentLanguage = After333Localization.CurrentLanguage;
            if (_isBannerShowing &&
                ReferenceEquals(_shownOutcomeState, state) &&
                _shownLanguage == currentLanguage)
            {
                return;
            }

            FormatCount++;
            var outcome = BattleOutcomeFormatter.Format(state);
            if (string.IsNullOrEmpty(outcome))
            {
                if (_isBannerShowing)
                {
                    _banner?.Hide();
                    _isBannerShowing = false;
                    _shownOutcome = null;
                    _shownOutcomeState = null;
                }

                return;
            }

            if (_banner == null)
            {
                var bannerObject = new GameObject("BattleOutcomeBanner", typeof(RectTransform));
                bannerObject.transform.SetParent(transform, false);
                _banner = bannerObject.AddComponent<BattleOutcomeBannerView>();
            }

            if (!_isBannerShowing || !string.Equals(_shownOutcome, outcome, StringComparison.Ordinal))
            {
                _banner.Show(outcome);
                _isBannerShowing = true;
                _shownOutcome = outcome;
            }

            _shownOutcomeState = state;
            _shownLanguage = currentLanguage;
        }

        private void ClearLegacyText()
        {
            if (_text == null) return;
            if (!string.IsNullOrEmpty(_text.text)) _text.text = string.Empty;
            if (_text.raycastTarget) _text.raycastTarget = false;
        }

        private void OnDisable()
        {
            if (_isBannerShowing)
            {
                _banner?.Hide();
                _isBannerShowing = false;
                _shownOutcome = null;
                _shownOutcomeState = null;
            }

            ClearLegacyText();
        }
    }
}
