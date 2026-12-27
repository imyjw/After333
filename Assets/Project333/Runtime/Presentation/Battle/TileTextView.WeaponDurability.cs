using System;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using TMPro;
using UnityEngine;

namespace Project333.Runtime.Presentation.Battle
{
    // Master equipped weapon display (user decision 2026-12-21):
    // 1. Stat bar: show remaining weapon durability as a yellow number just to the left of the sword/bow/staff attack icon.
    // 2. Board visual: swap Master's sprite & AnimatorOverrideController to Resources/Project333/BoardVisuals/MasterWeapon_<id>
    //    while a weapon is equipped, and restore Master's default visuals automatically when the weapon breaks.
    public sealed partial class TileTextView
    {
        public const string WeaponDurabilityTextName = "WeaponDurabilityText";
        public static readonly Color WeaponDurabilityTextColor = new Color(1f, 0.85f, 0.25f, 1f);
        private const float WeaponDurabilityIconGap = 3f;

        private TMP_Text _weaponDurabilityText;
        private bool _hasWeaponDurability;
        private int _cachedStatBarWeaponDurability;
        private TMP_Text _cachedStatBarWeaponDurabilityObj;
        private string _pendingMasterWeaponVisualKey;
        private bool _isRequestingMasterWeaponVisual;

        public bool IsWeaponDurabilityVisible =>
            _weaponDurabilityText != null && _weaponDurabilityText.gameObject.activeInHierarchy;

        public string WeaponDurabilityDisplayedText =>
            _weaponDurabilityText == null ? string.Empty : _weaponDurabilityText.text;

        public Color WeaponDurabilityColor =>
            _weaponDurabilityText == null ? Color.clear : _weaponDurabilityText.color;

        public RectTransform WeaponDurabilityRect =>
            _weaponDurabilityText == null ? null : _weaponDurabilityText.rectTransform;

        private void RefreshWeaponDurabilityState(OccupantState occupant)
        {
            var durability = occupant != null && occupant.Kind == OccupantKind.Master && occupant.HasEquippedWeapon
                ? occupant.EquippedWeaponDurability
                : 0;
            var show = _occupantStatRoot != null && durability > 0 && EnsureWeaponDurabilityText();
            _hasWeaponDurability = show;
            if (_weaponDurabilityText != null)
            {
                if (show)
                {
                    var text = durability.ToString();
                    if (!string.Equals(_weaponDurabilityText.text, text, StringComparison.Ordinal))
                    {
                        _weaponDurabilityText.text = text;
                    }
                }

                if (_weaponDurabilityText.gameObject.activeSelf != show)
                {
                    _weaponDurabilityText.gameObject.SetActive(show);
                }
            }
        }

        private bool EnsureWeaponDurabilityText()
        {
            if (_weaponDurabilityText != null) return true;
            if (!UnityEngine.Application.isPlaying || _occupantStatRoot == null) return false;
            var stale = _occupantStatRoot.Find(WeaponDurabilityTextName);
            if (stale != null) Destroy(stale.gameObject);
            _weaponDurabilityText = CreateStatText(WeaponDurabilityTextName, _occupantStatRoot, TextAlignmentOptions.Center);
            _weaponDurabilityText.gameObject.hideFlags = HideFlags.DontSave;
            _weaponDurabilityText.color = WeaponDurabilityTextColor;
            _weaponDurabilityText.gameObject.SetActive(false);
            return true;
        }

        private float WeaponDurabilityLaneWidth =>
            _hasWeaponDurability && _weaponDurabilityText != null
                ? MeasureStatTextWidth(_weaponDurabilityText) + WeaponDurabilityIconGap
                : 0f;

        private float PlaceWeaponDurability(float cursor, float fitScale, float textHeight)
        {
            if (!_hasWeaponDurability || _weaponDurabilityText == null) return cursor;
            var textWidth = MeasureStatTextWidth(_weaponDurabilityText);
            ApplyStatTextLayout(
                _weaponDurabilityText,
                new Vector2(cursor + textWidth * fitScale * 0.5f, 0f),
                new Vector2(textWidth, textHeight),
                fitScale);
            ApplyOccupantStatFont(_weaponDurabilityText);
            return cursor + (textWidth + WeaponDurabilityIconGap) * fitScale;
        }

        private void ApplyWeaponDurabilityColor(OccupantState occupant)
        {
            if (_weaponDurabilityText == null) return;
            // Silence (Erasure) keeps the equipped weapon active; only Drain/Sealbound dims the durability number.
            var muted = occupant != null && (occupant.IsDrained || occupant.IsSealbound);
            var color = muted ? _occupantStatErasureTextColor : WeaponDurabilityTextColor;
            if (_weaponDurabilityText.color != color)
            {
                _weaponDurabilityText.color = color;
            }
        }

        private string ResolveMasterWeaponVisualKey(OccupantState occupant)
        {
            if (occupant == null || occupant.Kind != OccupantKind.Master || !occupant.HasEquippedWeapon)
            {
                return string.Empty;
            }

            var visualId = occupant.EquippedWeaponCardId;
            if (_battleBootstrapper != null &&
                _battleBootstrapper.TryGetCardDefinition(occupant.EquippedWeaponCardId, out var def) &&
                def is WeaponSpellCardDefinition weapon &&
                !string.IsNullOrWhiteSpace(weapon.MasterWeaponVisualId))
            {
                visualId = weapon.MasterWeaponVisualId;
            }

            return WeaponRules.GetMasterWeaponVisualKey(visualId);
        }

        private void TryApplyMasterWeaponVisual(
            OccupantState occupant,
            ref Sprite boardSprite,
            ref RuntimeAnimatorController boardAnimatorController)
        {
            var visualKey = ResolveMasterWeaponVisualKey(occupant);
            if (string.IsNullOrEmpty(visualKey))
            {
                _pendingMasterWeaponVisualKey = null;
                return;
            }

            CardBoardVisualAsset visual = null;
            if (!UnityEngine.Application.isPlaying)
            {
                visual = CardBoardVisualLibrary.LoadNow(visualKey);
            }
            else if (!CardBoardVisualLibrary.TryGetLoaded(visualKey, out visual))
            {
                if (!CardBoardVisualLibrary.IsKnownMissing(visualKey))
                {
                    RequestMasterWeaponVisualLoad(visualKey);
                    CardBoardVisualLibrary.TryGetLoaded(visualKey, out visual);
                }
            }

            if (visual == null || !visual.HasVisual)
            {
                return;
            }

            if (visual.BoardSprite != null)
            {
                boardSprite = visual.BoardSprite;
            }

            if (visual.BoardAnimatorController != null)
            {
                boardAnimatorController = visual.BoardAnimatorController;
            }
        }

        private void RequestMasterWeaponVisualLoad(string visualKey)
        {
            if (string.Equals(_pendingMasterWeaponVisualKey, visualKey, StringComparison.Ordinal)) return;
            _pendingMasterWeaponVisualKey = visualKey;
            _isRequestingMasterWeaponVisual = true;
            try
            {
                CardBoardVisualLibrary.RequestLoad(visualKey, _ => OnMasterWeaponVisualLoaded(visualKey));
            }
            finally
            {
                _isRequestingMasterWeaponVisual = false;
            }
        }

        private void OnMasterWeaponVisualLoaded(string visualKey)
        {
            if (this == null || !string.Equals(_pendingMasterWeaponVisualKey, visualKey, StringComparison.Ordinal)) return;
            _pendingMasterWeaponVisualKey = null;
            if (_isRequestingMasterWeaponVisual) return;
            var current = _tileView == null ? null : _tileView.CurrentOccupant;
            if (!string.Equals(ResolveMasterWeaponVisualKey(current), visualKey, StringComparison.Ordinal)) return;
            _lastVisualWeaponKey = string.Empty;
            RefreshOccupantVisual();
        }
    }
}
