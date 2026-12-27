using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    public enum StatusDurationKind
    {
        Stun = 0,
        Freeze = 1,
        Seal = 2,
        ClosedDoorTraining = 3,
    }

    // Battle Scene #15 (Option A): displays timed status pixel icons and remaining turn digits
    // immediately to the right of HP on the occupant's bottom stat bar.
    public sealed partial class TileTextView
    {
        private const int MaxStatusDurationSlots = 4;
        private const float StatusDurationLeadingGap = 5f;
        private const float StatusDurationIconSizeSingleRow = 14f;
        private const float StatusDurationIconDigitGapSingleRow = 1.5f;
        private const float StatusDurationBadgeGapSingleRow = 4f;
        private const float StatusDurationFontScaleSingleRow = 0.84f;
        private const float StatusDurationMinFontSingleRow = 13f;

        private const float StatusDurationLeadingGapTwoRow = 3f;
        private const float StatusDurationIconSizeTwoRow = 12f;
        private const float StatusDurationIconDigitGapTwoRow = 0.75f;
        private const float StatusDurationColumnGapTwoRow = 2.5f;
        private const float StatusDurationFontScaleTwoRow = 0.74f;
        private const float StatusDurationMinFontTwoRow = 12.5f;
        private const float StatusDurationTwoRowOffsetY = 6.1f;
        private const float StatusDurationTwoRowScaleThreshold = 0.80f;
        private const float StatusDurationMaxBarGrowth = 68f;

        private static Sprite s_stunStatusIconSprite;
        private static Sprite s_freezeStatusIconSprite;
        private static Sprite s_sealStatusIconSprite;
        private static Sprite s_closedDoorStatusIconSprite;
        private static Material s_statusDurationDigitMaterial;
        private static TMP_FontAsset s_statusDurationDigitMaterialFont;
        private static readonly string[] s_cachedStatusDigits = BuildCachedStatusDigits();

        private StatusDurationSlot[] _statusDurationSlots;
        private int _activeStatusDurationCount;
        private StatusDurationKind _activeStatusKind0;
        private StatusDurationKind _activeStatusKind1;
        private StatusDurationKind _activeStatusKind2;
        private StatusDurationKind _activeStatusKind3;
        private int _activeStatusTurns0;
        private int _activeStatusTurns1;
        private int _activeStatusTurns2;
        private int _activeStatusTurns3;
        private bool _isStatusDurationTwoRowLayout;
        private int _cachedStatBarStunTurns;
        private int _cachedStatBarFreezeTurns;
        private int _cachedStatBarSealTurns;
        private int _cachedStatBarClosedDoorTurns;
        private bool _cachedStatBarAttackReadyForLayout;

        public int VisibleStatusDurationCount => _activeStatusDurationCount;
        public bool IsStatusDurationTwoRowLayout => _isStatusDurationTwoRowLayout;
        internal bool HasAllocatedStatusDurationObjects => _statusDurationSlots != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatusDurationIconCaches()
        {
            s_stunStatusIconSprite = null;
            s_freezeStatusIconSprite = null;
            s_sealStatusIconSprite = null;
            s_closedDoorStatusIconSprite = null;
            s_statusDurationDigitMaterial = null;
            s_statusDurationDigitMaterialFont = null;
        }

        public static void ResolveDisplayedStatusDurations(
            OccupantState occupant,
            out int stunTurns,
            out int freezeTurns,
            out int sealTurns,
            out int closedDoorTurns)
        {
            stunTurns = 0;
            freezeTurns = 0;
            sealTurns = 0;
            closedDoorTurns = 0;

            if (occupant == null || !occupant.IsAlive || (occupant.OwnerId == PlayerId.AI && occupant.IsHiding))
            {
                return;
            }

            if (occupant.StunTurnEndsRemaining > 0)
            {
                stunTurns = occupant.StunTurnEndsRemaining;
            }

            if (occupant.FreezeTurnEndsRemaining > 0)
            {
                freezeTurns = occupant.FreezeTurnEndsRemaining;
            }

            if (occupant.IsSealbound && !occupant.IsDemonKingRevivalPending && occupant.SealboundOwnerTurnStartsRemaining > 0)
            {
                sealTurns = occupant.SealboundOwnerTurnStartsRemaining;
            }

            if (occupant.ClosedDoorTurnEndsRemaining > 0)
            {
                closedDoorTurns = occupant.ClosedDoorTurnEndsRemaining;
            }
        }

        public bool TryGetVisibleStatusDuration(
            StatusDurationKind kind,
            out int remainingTurns,
            out RectTransform iconRect,
            out TMP_Text digitText)
        {
            remainingTurns = 0;
            iconRect = null;
            digitText = null;
            if (_statusDurationSlots == null || _activeStatusDurationCount <= 0)
            {
                return false;
            }

            for (var i = 0; i < _activeStatusDurationCount && i < _statusDurationSlots.Length; i++)
            {
                if (GetActiveStatusKind(i) != kind)
                {
                    continue;
                }

                var slot = _statusDurationSlots[i];
                if (slot == null || slot.Icon == null || slot.DigitText == null ||
                    !slot.Icon.gameObject.activeInHierarchy || !slot.DigitText.gameObject.activeInHierarchy)
                {
                    return false;
                }

                remainingTurns = GetActiveStatusTurns(i);
                iconRect = slot.Icon.rectTransform;
                digitText = slot.DigitText;
                return true;
            }

            return false;
        }

        public static Sprite GetStatusDurationIconSprite(StatusDurationKind kind)
        {
            switch (kind)
            {
                case StatusDurationKind.Stun:
                    if (s_stunStatusIconSprite == null)
                    {
                        s_stunStatusIconSprite = CreateStatusDurationSprite(
                            "TileStatusStunIcon",
                            new[]
                            {
                                ".......DD.......",
                                "......DHHD......",
                                ".....DHXXSD.....",
                                ".....DHXXSD.....",
                                "DDDDDHXXXXSDDDDD",
                                "DHHHHXXXXXXSSSSD",
                                ".DHHXXXXXXXXSSD.",
                                "..DHXXXXXXXXSD..",
                                "...DXXXXXXXSD...",
                                "...DXXXXXXSSD...",
                                "..DXXXXXXXXSSD..",
                                "..DXXXXDDXXXSD..",
                                ".DXXXSD..DXXSSD.",
                                ".DXXSD....DXSSD.",
                                ".DDDD......DDDD.",
                                "................",
                            },
                            main: new Color(1.00f, 0.88f, 0.24f, 1f),
                            highlight: new Color(1.00f, 0.98f, 0.72f, 1f),
                            shade: new Color(0.86f, 0.58f, 0.08f, 1f),
                            dark: new Color(0.36f, 0.20f, 0.03f, 1f));
                    }

                    return s_stunStatusIconSprite;

                case StatusDurationKind.Freeze:
                    if (s_freezeStatusIconSprite == null)
                    {
                        s_freezeStatusIconSprite = CreateStatusDurationSprite(
                            "TileStatusFreezeIcon",
                            new[]
                            {
                                ".......DD.......",
                                "......DHHD......",
                                "..DD..DHXD..DD..",
                                ".DHXD.HXXS.DXSD.",
                                "..DXSDHXXSDXSD..",
                                "...DHXXXXXXSD...",
                                ".DDHXXHXXHXXSDD.",
                                "DHHHXXXXXXXXSSSD",
                                "DHHHXXXXXXXXSSSD",
                                ".DDSXXHXXHXXSDD.",
                                "...DSXXXXXXSD...",
                                "..DXSDXSSHDSXD..",
                                ".DXSD.SXXS.DXSD.",
                                "..DD..DSXD..DD..",
                                "......DSSD......",
                                ".......DD.......",
                            },
                            main: new Color(0.50f, 0.93f, 1.00f, 1f),
                            highlight: new Color(0.92f, 1.00f, 1.00f, 1f),
                            shade: new Color(0.20f, 0.64f, 0.88f, 1f),
                            dark: new Color(0.06f, 0.24f, 0.38f, 1f));
                    }

                    return s_freezeStatusIconSprite;

                case StatusDurationKind.Seal:
                    if (s_sealStatusIconSprite == null)
                    {
                        s_sealStatusIconSprite = CreateStatusDurationSprite(
                            "TileStatusSealIcon",
                            new[]
                            {
                                ".....DDDDDD.....",
                                "....DHHHHSSD....",
                                "...DHHDDDDSSD...",
                                "...DHXD..DXSD...",
                                "...DHXD..DXSD...",
                                "...DHXD..DXSD...",
                                "..DDDDDDDDDDDD..",
                                ".DHHHHHHHHHHSSD.",
                                ".DHXXXXXXXXXSSD.",
                                ".DHXXXDDDDXXSSD.",
                                ".DHXXXDDDDXXSSD.",
                                ".DHXXXXDDXXSSSD.",
                                ".DHXXXXDDXXSSSD.",
                                ".DSXXXXXXXXSSSD.",
                                ".DSSSSSSSSSSSSD.",
                                "..DDDDDDDDDDDD..",
                            },
                            main: new Color(0.73f, 0.49f, 1.00f, 1f),
                            highlight: new Color(0.90f, 0.80f, 1.00f, 1f),
                            shade: new Color(0.49f, 0.27f, 0.80f, 1f),
                            dark: new Color(0.16f, 0.06f, 0.30f, 1f));
                    }

                    return s_sealStatusIconSprite;

                default:
                    if (s_closedDoorStatusIconSprite == null)
                    {
                        s_closedDoorStatusIconSprite = CreateStatusDurationSprite(
                            "TileStatusClosedDoorIcon",
                            new[]
                            {
                                ".DDDDDDDDDDDDDD.",
                                ".DXXXXXXXXXXSSD.",
                                ".DSSSSSSSSSSSSD.",
                                "..DDHHHHHHHHDD..",
                                "...DHHHHHHHSD...",
                                "....DHHHHHSD....",
                                ".....DHHHSD.....",
                                "......DHHD......",
                                "......DXSD......",
                                ".....D.HH.D.....",
                                "....D..HH..D....",
                                "...D..XXXX..D...",
                                "...D.XXXXXX.D...",
                                "..DDXXXXXXXXDD..",
                                ".DXXXXXXXXXXSSD.",
                                ".DDDDDDDDDDDDDD.",
                            },
                            main: new Color(1.00f, 0.61f, 0.18f, 1f),
                            highlight: new Color(1.00f, 0.88f, 0.54f, 1f),
                            shade: new Color(0.78f, 0.35f, 0.07f, 1f),
                            dark: new Color(0.24f, 0.10f, 0.03f, 1f));
                    }

                    return s_closedDoorStatusIconSprite;
            }
        }

        private void RefreshStatusDurationState(int stunTurns, int freezeTurns, int sealTurns, int closedDoorTurns)
        {
            var count = 0;
            if (stunTurns > 0)
            {
                SetActiveStatusEntry(count++, StatusDurationKind.Stun, stunTurns);
            }

            if (freezeTurns > 0)
            {
                SetActiveStatusEntry(count++, StatusDurationKind.Freeze, freezeTurns);
            }

            if (sealTurns > 0)
            {
                SetActiveStatusEntry(count++, StatusDurationKind.Seal, sealTurns);
            }

            if (closedDoorTurns > 0)
            {
                SetActiveStatusEntry(count++, StatusDurationKind.ClosedDoorTraining, closedDoorTurns);
            }

            _activeStatusDurationCount = count;
            if (count == 0)
            {
                _isStatusDurationTwoRowLayout = false;
                HideStatusDurationBadges();
                return;
            }

            if (_occupantStatRoot == null || !EnsureStatusDurationSlots())
            {
                _activeStatusDurationCount = 0;
                _isStatusDurationTwoRowLayout = false;
                return;
            }

            var font = ResolveStatusDurationFont();
            var sharedMaterial = ResolveStatusDurationDigitMaterial(font);
            for (var i = 0; i < MaxStatusDurationSlots; i++)
            {
                var slot = _statusDurationSlots[i];
                var active = i < count;
                if (!active)
                {
                    SetStatusSlotActive(slot, false);
                    continue;
                }

                var kind = GetActiveStatusKind(i);
                var turns = GetActiveStatusTurns(i);
                var sprite = GetStatusDurationIconSprite(kind);
                if (slot.Icon.sprite != sprite)
                {
                    slot.Icon.sprite = sprite;
                }

                if (slot.Icon.color != Color.white)
                {
                    slot.Icon.color = Color.white;
                }

                if (font != null && slot.DigitText.font != font)
                {
                    slot.DigitText.font = font;
                }

                if (sharedMaterial != null && slot.DigitText.fontSharedMaterial != sharedMaterial)
                {
                    slot.DigitText.fontSharedMaterial = sharedMaterial;
                }

                var digit = FormatStatusDurationDigit(turns);
                if (!string.Equals(slot.DigitText.text, digit, StringComparison.Ordinal))
                {
                    slot.DigitText.text = digit;
                }

                if (slot.DigitText.color != Color.white)
                {
                    slot.DigitText.color = Color.white;
                }

                SetStatusSlotActive(slot, true);
            }
        }

        private void HideStatusDurationBadges()
        {
            _activeStatusDurationCount = 0;
            _isStatusDurationTwoRowLayout = false;
            if (_statusDurationSlots == null)
            {
                return;
            }

            for (var i = 0; i < _statusDurationSlots.Length; i++)
            {
                SetStatusSlotActive(_statusDurationSlots[i], false);
            }
        }

        private void DestroyStatusDurationObjects()
        {
            if (_statusDurationSlots == null)
            {
                return;
            }

            for (var i = 0; i < _statusDurationSlots.Length; i++)
            {
                var slot = _statusDurationSlots[i];
                if (slot == null)
                {
                    continue;
                }

                if (slot.Icon != null)
                {
                    if (UnityEngine.Application.isPlaying) Destroy(slot.Icon.gameObject);
                    else DestroyImmediate(slot.Icon.gameObject);
                }

                if (slot.DigitText != null)
                {
                    if (UnityEngine.Application.isPlaying) Destroy(slot.DigitText.gameObject);
                    else DestroyImmediate(slot.DigitText.gameObject);
                }
            }

            _statusDurationSlots = null;
            _activeStatusDurationCount = 0;
            _isStatusDurationTwoRowLayout = false;
        }

        private bool EnsureStatusDurationSlots()
        {
            if (_statusDurationSlots != null)
            {
                var allValid = true;
                for (var i = 0; i < MaxStatusDurationSlots; i++)
                {
                    var slot = _statusDurationSlots[i];
                    if (slot == null || slot.Icon == null || slot.DigitText == null ||
                        slot.Icon.transform.parent != _occupantStatRoot ||
                        slot.DigitText.transform.parent != _occupantStatRoot)
                    {
                        allValid = false;
                        break;
                    }
                }

                if (allValid)
                {
                    return true;
                }
            }

            if (!UnityEngine.Application.isPlaying || _occupantStatRoot == null)
            {
                return false;
            }

            _statusDurationSlots = new StatusDurationSlot[MaxStatusDurationSlots];
            for (var i = 0; i < MaxStatusDurationSlots; i++)
            {
                var iconName = $"StatusDurationIcon_{i}";
                var digitName = $"StatusDurationDigit_{i}";
                var staleIcon = _occupantStatRoot.Find(iconName);
                if (staleIcon != null) Destroy(staleIcon.gameObject);
                var staleDigit = _occupantStatRoot.Find(digitName);
                if (staleDigit != null) Destroy(staleDigit.gameObject);

                var icon = CreateStatImage(iconName, _occupantStatRoot);
                icon.gameObject.hideFlags = HideFlags.DontSave;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.color = Color.white;
                icon.gameObject.SetActive(false);

                var digit = CreateStatText(digitName, _occupantStatRoot, TextAlignmentOptions.MidlineLeft);
                digit.gameObject.hideFlags = HideFlags.DontSave;
                digit.raycastTarget = false;
                digit.color = Color.white;
                digit.gameObject.SetActive(false);

                _statusDurationSlots[i] = new StatusDurationSlot(icon, digit);
            }

            return true;
        }

        private float MeasureSingleRowStatusDurationLaneWidth()
        {
            if (_activeStatusDurationCount <= 0 || _statusDurationSlots == null)
            {
                return 0f;
            }

            var fontSize = ResolveStatusDurationFontSize(twoRow: false);
            var width = StatusDurationLeadingGap;
            for (var i = 0; i < _activeStatusDurationCount; i++)
            {
                if (i > 0)
                {
                    width += StatusDurationBadgeGapSingleRow;
                }

                var digitWidth = MeasureStatusDurationDigitWidth(_statusDurationSlots[i].DigitText, fontSize);
                width += StatusDurationIconSizeSingleRow + StatusDurationIconDigitGapSingleRow + digitWidth;
            }

            return width;
        }

        private float MeasureTwoRowStatusDurationLaneWidth()
        {
            if (_activeStatusDurationCount <= 0 || _statusDurationSlots == null)
            {
                return 0f;
            }

            var fontSize = ResolveStatusDurationFontSize(twoRow: true);
            var columns = (_activeStatusDurationCount + 1) / 2;
            var width = StatusDurationLeadingGapTwoRow;
            for (var col = 0; col < columns; col++)
            {
                if (col > 0)
                {
                    width += StatusDurationColumnGapTwoRow;
                }

                width += MeasureTwoRowStatusColumnWidth(col, fontSize);
            }

            return width;
        }

        private float MeasureTwoRowStatusColumnWidth(int columnIndex, float fontSize)
        {
            var topIndex = columnIndex;
            var bottomIndex = columnIndex + ((_activeStatusDurationCount + 1) / 2);
            var maxWidth = 0f;
            if (topIndex < _activeStatusDurationCount)
            {
                var digitWidth = MeasureStatusDurationDigitWidth(_statusDurationSlots[topIndex].DigitText, fontSize);
                maxWidth = Mathf.Max(maxWidth, StatusDurationIconSizeTwoRow + StatusDurationIconDigitGapTwoRow + digitWidth);
            }

            if (bottomIndex < _activeStatusDurationCount)
            {
                var digitWidth = MeasureStatusDurationDigitWidth(_statusDurationSlots[bottomIndex].DigitText, fontSize);
                maxWidth = Mathf.Max(maxWidth, StatusDurationIconSizeTwoRow + StatusDurationIconDigitGapTwoRow + digitWidth);
            }

            return maxWidth;
        }

        private void PlaceStatusDurationBadges(float cursor, float fitScale, bool useTwoRow)
        {
            _isStatusDurationTwoRowLayout = useTwoRow && _activeStatusDurationCount >= 2;
            if (_activeStatusDurationCount <= 0 || _statusDurationSlots == null)
            {
                return;
            }

            var font = ResolveStatusDurationFont();
            var sharedMaterial = ResolveStatusDurationDigitMaterial(font);
            if (!_isStatusDurationTwoRowLayout)
            {
                var fontSize = ResolveStatusDurationFontSize(twoRow: false);
                var textHeight = Mathf.Max(16f, _occupantStatBarSize.y - 4f);
                var x = cursor + StatusDurationLeadingGap * fitScale;
                for (var i = 0; i < _activeStatusDurationCount; i++)
                {
                    if (i > 0)
                    {
                        x += StatusDurationBadgeGapSingleRow * fitScale;
                    }

                    var slot = _statusDurationSlots[i];
                    var iconScaled = StatusDurationIconSizeSingleRow * fitScale;
                    var digitWidth = MeasureStatusDurationDigitWidth(slot.DigitText, fontSize);
                    ApplyStatusSlotLayout(
                        slot,
                        iconPos: new Vector2(x + iconScaled * 0.5f, 0f),
                        iconSize: StatusDurationIconSizeSingleRow,
                        digitPos: new Vector2(x + iconScaled + (StatusDurationIconDigitGapSingleRow + digitWidth * 0.5f) * fitScale, 0f),
                        digitSize: new Vector2(digitWidth, textHeight),
                        fontSize: fontSize,
                        scale: fitScale,
                        font: font,
                        sharedMaterial: sharedMaterial);
                    x += (StatusDurationIconSizeSingleRow + StatusDurationIconDigitGapSingleRow + digitWidth) * fitScale;
                }

                return;
            }

            var twoRowFontSize = ResolveStatusDurationFontSize(twoRow: true);
            var rowHeight = Mathf.Max(11f, (_occupantStatBarSize.y - 2f) * 0.5f);
            var columns = (_activeStatusDurationCount + 1) / 2;
            var colX = cursor + StatusDurationLeadingGapTwoRow * fitScale;
            var rowOffsetY = Mathf.Min(StatusDurationTwoRowOffsetY, Mathf.Max(4.5f, (_occupantStatBarSize.y - rowHeight) * 0.5f));
            for (var col = 0; col < columns; col++)
            {
                if (col > 0)
                {
                    colX += StatusDurationColumnGapTwoRow * fitScale;
                }

                var colWidth = MeasureTwoRowStatusColumnWidth(col, twoRowFontSize);
                PlaceTwoRowStatusSlot(col, colX, +rowOffsetY, rowHeight, twoRowFontSize, fitScale, font, sharedMaterial);
                var bottomIndex = col + columns;
                if (bottomIndex < _activeStatusDurationCount)
                {
                    PlaceTwoRowStatusSlot(bottomIndex, colX, -rowOffsetY, rowHeight, twoRowFontSize, fitScale, font, sharedMaterial);
                }

                colX += colWidth * fitScale;
            }
        }

        private void PlaceTwoRowStatusSlot(
            int slotIndex,
            float columnLeftX,
            float centerY,
            float rowHeight,
            float fontSize,
            float fitScale,
            TMP_FontAsset font,
            Material sharedMaterial)
        {
            var slot = _statusDurationSlots[slotIndex];
            var iconScaled = StatusDurationIconSizeTwoRow * fitScale;
            var digitWidth = MeasureStatusDurationDigitWidth(slot.DigitText, fontSize);
            ApplyStatusSlotLayout(
                slot,
                iconPos: new Vector2(columnLeftX + iconScaled * 0.5f, centerY),
                iconSize: StatusDurationIconSizeTwoRow,
                digitPos: new Vector2(columnLeftX + iconScaled + (StatusDurationIconDigitGapTwoRow + digitWidth * 0.5f) * fitScale, centerY),
                digitSize: new Vector2(digitWidth, rowHeight),
                fontSize: fontSize,
                scale: fitScale,
                font: font,
                sharedMaterial: sharedMaterial);
        }

        private static void ApplyStatusSlotLayout(
            StatusDurationSlot slot,
            Vector2 iconPos,
            float iconSize,
            Vector2 digitPos,
            Vector2 digitSize,
            float fontSize,
            float scale,
            TMP_FontAsset font,
            Material sharedMaterial)
        {
            var iconRect = slot.Icon.rectTransform;
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = iconPos;
            iconRect.sizeDelta = new Vector2(iconSize, iconSize);
            iconRect.localScale = new Vector3(scale, scale, 1f);
            slot.Icon.raycastTarget = false;

            var digit = slot.DigitText;
            if (font != null && digit.font != font)
            {
                digit.font = font;
            }

            if (sharedMaterial != null && digit.fontSharedMaterial != sharedMaterial)
            {
                digit.fontSharedMaterial = sharedMaterial;
            }

            digit.fontSize = fontSize;
            digit.alignment = TextAlignmentOptions.Center;
            digit.raycastTarget = false;
            var digitRect = digit.rectTransform;
            digitRect.anchorMin = new Vector2(0.5f, 0.5f);
            digitRect.anchorMax = new Vector2(0.5f, 0.5f);
            digitRect.pivot = new Vector2(0.5f, 0.5f);
            digitRect.anchoredPosition = digitPos;
            digitRect.sizeDelta = digitSize;
            digitRect.localScale = new Vector3(scale, scale, 1f);
        }

        private float ResolveStatusDurationFontSize(bool twoRow)
        {
            return twoRow
                ? Mathf.Max(StatusDurationMinFontTwoRow, _occupantStatFontSize * StatusDurationFontScaleTwoRow)
                : Mathf.Max(StatusDurationMinFontSingleRow, _occupantStatFontSize * StatusDurationFontScaleSingleRow);
        }

        private TMP_FontAsset ResolveStatusDurationFont()
        {
            if (_occupantStatFontOverride != null)
            {
                return _occupantStatFontOverride;
            }

            if (_occupantStatHpText != null && _occupantStatHpText.font != null)
            {
                return _occupantStatHpText.font;
            }

            return _text != null ? _text.font : null;
        }

        private static Material ResolveStatusDurationDigitMaterial(TMP_FontAsset font)
        {
            if (font == null || font.material == null)
            {
                return null;
            }

            if (s_statusDurationDigitMaterial != null && s_statusDurationDigitMaterialFont == font)
            {
                return s_statusDurationDigitMaterial;
            }

            var material = new Material(font.material)
            {
                name = "StatusDurationDigitOutline",
                hideFlags = HideFlags.HideAndDontSave,
            };
            material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.14f);
            material.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.02f, 0.02f, 0.04f, 1f));
            material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.10f);
            material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.90f));
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.30f);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.30f);
            material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.05f);
            s_statusDurationDigitMaterial = material;
            s_statusDurationDigitMaterialFont = font;
            return material;
        }

        private float MeasureStatusDurationDigitWidth(TMP_Text digitText, float fontSize)
        {
            if (digitText == null)
            {
                return fontSize * 0.55f;
            }

            var font = ResolveStatusDurationFont();
            if (font != null && digitText.font != font)
            {
                digitText.font = font;
            }

            digitText.fontSize = fontSize;
            return Mathf.Max(fontSize * 0.48f, digitText.preferredWidth);
        }

        private void SetActiveStatusEntry(int index, StatusDurationKind kind, int turns)
        {
            switch (index)
            {
                case 0: _activeStatusKind0 = kind; _activeStatusTurns0 = turns; break;
                case 1: _activeStatusKind1 = kind; _activeStatusTurns1 = turns; break;
                case 2: _activeStatusKind2 = kind; _activeStatusTurns2 = turns; break;
                default: _activeStatusKind3 = kind; _activeStatusTurns3 = turns; break;
            }
        }

        private StatusDurationKind GetActiveStatusKind(int index)
        {
            switch (index)
            {
                case 0: return _activeStatusKind0;
                case 1: return _activeStatusKind1;
                case 2: return _activeStatusKind2;
                default: return _activeStatusKind3;
            }
        }

        private int GetActiveStatusTurns(int index)
        {
            switch (index)
            {
                case 0: return _activeStatusTurns0;
                case 1: return _activeStatusTurns1;
                case 2: return _activeStatusTurns2;
                default: return _activeStatusTurns3;
            }
        }

        private static void SetStatusSlotActive(StatusDurationSlot slot, bool isActive)
        {
            if (slot == null)
            {
                return;
            }

            if (slot.Icon != null && slot.Icon.gameObject.activeSelf != isActive)
            {
                slot.Icon.gameObject.SetActive(isActive);
            }

            if (slot.DigitText != null && slot.DigitText.gameObject.activeSelf != isActive)
            {
                slot.DigitText.gameObject.SetActive(isActive);
            }
        }

        private static string FormatStatusDurationDigit(int turns)
        {
            if (turns >= 0 && turns < s_cachedStatusDigits.Length)
            {
                return s_cachedStatusDigits[turns];
            }

            return turns.ToString();
        }

        private static string[] BuildCachedStatusDigits()
        {
            var table = new string[100];
            for (var i = 0; i < table.Length; i++)
            {
                table[i] = i.ToString();
            }

            return table;
        }

        private static Sprite CreateStatusDurationSprite(
            string name,
            IReadOnlyList<string> rows,
            Color main,
            Color highlight,
            Color shade,
            Color dark)
        {
            var height = rows.Count;
            var width = rows[0].Length;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name + "Texture",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };

            var clear = new Color(0f, 0f, 0f, 0f);
            for (var y = 0; y < height; y++)
            {
                var row = rows[y];
                for (var x = 0; x < width; x++)
                {
                    Color pixel;
                    switch (row[x])
                    {
                        case 'X': pixel = main; break;
                        case 'H': pixel = highlight; break;
                        case 'S': pixel = shade; break;
                        case 'D': pixel = dark; break;
                        default: pixel = clear; break;
                    }

                    texture.SetPixel(x, height - y - 1, pixel);
                }
            }

            texture.Apply(false, false);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 16f);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private sealed class StatusDurationSlot
        {
            public StatusDurationSlot(Image icon, TMP_Text digitText)
            {
                Icon = icon;
                DigitText = digitText;
            }

            public Image Icon { get; }
            public TMP_Text DigitText { get; }
        }
    }
}
