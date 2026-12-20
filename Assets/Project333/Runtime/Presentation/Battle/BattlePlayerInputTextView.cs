using System;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Presentation.Localization;
using TMPro;
using UnityEngine;

namespace Project333.Runtime.Presentation.Battle
{
    public sealed class BattlePlayerInputTextView : MonoBehaviour
    {
        [SerializeField] private BattlePlayerInputController _inputController;
        [SerializeField] private TMP_Text _selectedCardText;
        [SerializeField] private TMP_Text _selectedOccupantText;
        [SerializeField] private TMP_Text _interactionStatusText;

        private string _lastSelectedCardText;
        private string _lastSelectedOccupantText;
        private string _lastInteractionStatusText;
        private bool _hasCachedInputs;
        private string _cachedSelectedCardId;
        private bool _cachedHasSelectedUnit;
        private TileCoord _cachedSelectedUnitCoord;
        private string _cachedInteractionStatus;
        private GameLanguage _cachedLanguage;
        private TMP_Text _cachedSelectedCardTarget;
        private TMP_Text _cachedSelectedOccupantTarget;
        private TMP_Text _cachedInteractionStatusTarget;

        internal int FormatCount { get; private set; }

        private void LateUpdate()
        {
            Refresh();
        }

        [ContextMenu("Refresh")]
        public void Refresh()
        {
            var selectedCardId = _inputController == null ? string.Empty : (_inputController.SelectedCardId ?? string.Empty);
            var hasSelectedUnit = _inputController != null && _inputController.HasSelectedUnit;
            var selectedUnitCoord = hasSelectedUnit ? _inputController.SelectedUnitCoord : default;
            var interactionStatus = _inputController == null ? string.Empty : (_inputController.InteractionStatus ?? string.Empty);
            var language = After333Localization.CurrentLanguage;

            if (_hasCachedInputs &&
                _cachedHasSelectedUnit == hasSelectedUnit &&
                _cachedSelectedUnitCoord == selectedUnitCoord &&
                _cachedLanguage == language &&
                _cachedSelectedCardTarget == _selectedCardText &&
                _cachedSelectedOccupantTarget == _selectedOccupantText &&
                _cachedInteractionStatusTarget == _interactionStatusText &&
                string.Equals(_cachedSelectedCardId, selectedCardId, StringComparison.Ordinal) &&
                string.Equals(_cachedInteractionStatus, interactionStatus, StringComparison.Ordinal))
            {
                return;
            }

            _hasCachedInputs = true;
            _cachedSelectedCardId = selectedCardId;
            _cachedHasSelectedUnit = hasSelectedUnit;
            _cachedSelectedUnitCoord = selectedUnitCoord;
            _cachedInteractionStatus = interactionStatus;
            _cachedLanguage = language;
            _cachedSelectedCardTarget = _selectedCardText;
            _cachedSelectedOccupantTarget = _selectedOccupantText;
            _cachedInteractionStatusTarget = _interactionStatusText;
            FormatCount++;

            var selectedCardText = BattlePlayerInputFormatter.FormatSelectedCard(selectedCardId);
            var selectedOccupantText = BattlePlayerInputFormatter.FormatSelectedOccupant(
                hasSelectedUnit,
                selectedUnitCoord);
            var interactionStatusText = BattlePlayerInputFormatter.FormatInteractionStatus(interactionStatus);

            if (_selectedCardText != null && _lastSelectedCardText != selectedCardText)
            {
                _selectedCardText.text = BattleRichTextStyler.StylePlayerInputLabel(selectedCardText);
                _lastSelectedCardText = selectedCardText;
            }

            if (_selectedOccupantText != null && _lastSelectedOccupantText != selectedOccupantText)
            {
                _selectedOccupantText.text = BattleRichTextStyler.StylePlayerInputLabel(selectedOccupantText);
                _lastSelectedOccupantText = selectedOccupantText;
            }

            if (_interactionStatusText != null && _lastInteractionStatusText != interactionStatusText)
            {
                _interactionStatusText.text = BattleRichTextStyler.StyleInteractionStatus(interactionStatusText);
                _lastInteractionStatusText = interactionStatusText;
            }
        }
    }
}
