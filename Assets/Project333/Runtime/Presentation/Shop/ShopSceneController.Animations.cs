using System;
using System.Collections.Generic;
using System.Globalization;
using Project333.Runtime.Application.Accounts;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Shop
{
    // AG-20261227-05: Shop Step 6 ambient lantern/candle flicker & server-confirmed reward flight animations.
    // Preserves CDX-20261227-02 MerchantPanel/MerchantBuy/MerchantAd design and Shop_VSlice.unity untouched.
    public sealed partial class ShopSceneController
    {
        public enum ShopRewardGrantKind
        {
            Ticket,
            GeneralPack,
            Stardust,
            RewardedAdTicket
        }

        private readonly struct AmbientLightZoneDef
        {
            public readonly string Name;
            public readonly float U0, V0, U1, V1;
            public readonly float Freq1, Freq2, Freq3;
            public readonly float Phase;
            public readonly float MinAlpha;
            public readonly float ScaleAmp;

            public AmbientLightZoneDef(
                string name,
                float u0, float v0, float u1, float v1,
                float freq1, float freq2, float freq3,
                float phase, float minAlpha, float scaleAmp)
            {
                Name = name;
                U0 = u0; V0 = v0; U1 = u1; V1 = v1;
                Freq1 = freq1; Freq2 = freq2; Freq3 = freq3;
                Phase = phase;
                MinAlpha = minAlpha;
                ScaleAmp = scaleAmp;
            }
        }

        // Five isolated warm light regions matching ShopBackgroundLights.png (640x360).
        // Each flickers with independent frequencies and phase so lanterns/candles never blink in unison.
        private static readonly AmbientLightZoneDef[] AmbientLightZones =
        {
            new AmbientLightZoneDef("LeftWallLanternLight",   0.0000f, 0.3861f, 0.1594f, 0.6944f, 1.35f, 2.75f, 5.10f, 0.00f, 0.85f, 0.012f),
            new AmbientLightZoneDef("LeftMidSconceLight",     0.1594f, 0.3861f, 0.2406f, 0.6944f, 2.15f, 4.65f, 7.30f, 1.73f, 0.76f, 0.018f),
            new AmbientLightZoneDef("LeftCounterCandleLight", 0.0000f, 0.1194f, 0.1141f, 0.3000f, 1.85f, 3.90f, 6.80f, 3.41f, 0.78f, 0.018f),
            new AmbientLightZoneDef("RightInnerSconceLight",  0.7609f, 0.4472f, 0.8453f, 0.6250f, 2.40f, 5.05f, 8.10f, 5.09f, 0.76f, 0.018f),
            new AmbientLightZoneDef("RightWallSconceLight",   0.8578f, 0.4389f, 1.0000f, 0.7361f, 1.55f, 3.25f, 5.95f, 2.57f, 0.83f, 0.014f)
        };

        private const int MaxFlightIconsPerGrant = 3;
        private const int MaxActiveFlightSlots = 12;
        private const int MaxActiveLabelSlots = 4;
        private const int MaxTargetPulseSlots = 3;
        private const float SingleFlightDuration = 0.58f;
        private const float MultiFlightDuration = 0.56f;
        private const float MultiFlightStagger = 0.07f;
        private const float GrantLabelDuration = 0.78f;
        private const float TargetPulseDuration = 0.20f;
        private const float TargetPulseScaleBoost = 0.22f;
        private const float FlightIconBaseSize = 54f;

        private struct FlightSlot
        {
            public bool Active;
            public Image View;
            public Vector2 Start;
            public Vector2 Control;
            public Vector2 End;
            public float Delay;
            public float Elapsed;
            public float Duration;
            public int PulseTargetIndex;
            public RectTransform PulseTarget;
        }

        private struct LabelSlot
        {
            public bool Active;
            public Text View;
            public Vector2 Start;
            public float Elapsed;
            public float Duration;
        }

        private struct PulseSlot
        {
            public bool Active;
            public RectTransform Target;
            public Vector3 BaseScale;
            public float Elapsed;
            public float Duration;
        }

        private readonly RawImage[] _ambientLightViews = new RawImage[AmbientLightZones.Length];
        private bool _ambientLightsInitialized;
        private float _ambientClock;

        private RectTransform _rewardAnimLayer;
        private readonly FlightSlot[] _flightSlots = new FlightSlot[MaxActiveFlightSlots];
        private readonly LabelSlot[] _labelSlots = new LabelSlot[MaxActiveLabelSlots];
        private readonly PulseSlot[] _pulseSlots = new PulseSlot[MaxTargetPulseSlots];
        private readonly Vector3[] _animCornerBuffer = new Vector3[4];
        private readonly HashSet<string> _playedGrantKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private Sprite _cachedTicketFlightSprite;
        private Sprite _cachedPackFlightSprite;
        private Sprite _cachedStardustFlightSprite;

        public int ActiveRewardFlightCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < _flightSlots.Length; i++)
                    if (_flightSlots[i].Active) count++;
                return count;
            }
        }

        public int ActiveRewardLabelCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < _labelSlots.Length; i++)
                    if (_labelSlots[i].Active) count++;
                return count;
            }
        }

        public int ActiveTargetPulseCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < _pulseSlots.Length; i++)
                    if (_pulseSlots[i].Active) count++;
                return count;
            }
        }

        public int AmbientLightZoneCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < _ambientLightViews.Length; i++)
                    if (_ambientLightViews[i] != null && _ambientLightViews[i].gameObject.activeInHierarchy) count++;
                return count;
            }
        }

        public RectTransform RewardAnimationLayer => _rewardAnimLayer;

        public bool IsRewardAnimationLayerBelowPurchaseDialog =>
            _rewardAnimLayer == null || _purchaseShade == null ||
            _rewardAnimLayer.GetSiblingIndex() < _purchaseShade.GetSiblingIndex();

        internal bool PlayConfirmedRewardedAdAnimation(
            string attemptId, int ticketCount, string owner, string sessionToken, string serverUrl)
        {
            return TryPlayShopRewardGrantAnimation(
                ShopRewardGrantKind.RewardedAdTicket, attemptId, ticketCount, owner, sessionToken, serverUrl);
        }

        internal bool TryPlayShopRewardGrantAnimation(
            ShopRewardGrantKind kind,
            string grantId,
            int amount,
            string owner,
            string sessionToken,
            string serverUrl)
        {
            if (this == null || !isActiveAndEnabled || IsTutorialShopMode || amount <= 0) return false;
            if (!AccountSessionState.IsAuthenticated) return false;
            if (!string.Equals(owner, AccountSessionState.AccountId, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(sessionToken, AccountSessionState.SessionToken, StringComparison.Ordinal) ||
                !string.Equals(serverUrl, AccountServerUrl, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            // Deduplicate per confirmed purchase requestId / ad attemptId so replays or duplicate callbacks never double-play.
            var trimmedId = grantId?.Trim() ?? string.Empty;
            if (trimmedId.Length > 0)
            {
                var dedupeKey = ((int)kind).ToString(CultureInfo.InvariantCulture) + ":" + trimmedId;
                if (!_playedGrantKeys.Add(dedupeKey)) return false;
            }

            if (!ResolveFlightEndpoints(kind, out var sourceRect, out var targetRect, out var pulseIndex, out var iconSprite))
                return false;

            EnsureRewardAnimationLayer();
            if (_rewardAnimLayer == null) return false;
            OrderRewardAnimationLayer();

            // Refresh wallet layout once on grant confirmation (dirty-checked inside AccountWalletView, never per frame).
            var walletView = _accountText != null ? _accountText.GetComponent<AccountWalletView>() : null;
            walletView?.ApplyLayout();

            if (!TryGetVisualCenterInLayer(sourceRect, out var startPoint) ||
                !TryGetVisualCenterInLayer(targetRect, out var endPoint))
            {
                return false;
            }

            var iconCount = Mathf.Clamp(amount, 1, MaxFlightIconsPerGrant);
            var flightDuration = iconCount > 1 ? MultiFlightDuration : SingleFlightDuration;
            var delta = endPoint - startPoint;
            var distance = delta.magnitude;
            var dir = distance > 1f ? delta / distance : Vector2.up;
            var perp = new Vector2(-dir.y, dir.x);
            // Keep arc gently curving upward/outward on screen regardless of left-to-right or right-to-left travel.
            if (perp.y < 0f) perp = -perp;
            var baseArcHeight = Mathf.Clamp(distance * 0.18f, 36f, 120f);
            var midpoint = (startPoint + endPoint) * 0.5f;

            for (var i = 0; i < iconCount; i++)
            {
                var slotIndex = AcquireFlightSlot();
                var view = EnsureFlightView(slotIndex);
                view.sprite = iconSprite;
                view.color = new Color(1f, 1f, 1f, 0f);
                view.rectTransform.anchoredPosition = startPoint;
                view.rectTransform.sizeDelta = new Vector2(FlightIconBaseSize, FlightIconBaseSize);
                view.rectTransform.localScale = Vector3.one * 0.65f;
                view.gameObject.SetActive(true);

                var fanOffset = iconCount == 1 ? 0f : (i - (iconCount - 1) * 0.5f) * 26f;
                var control = midpoint + perp * (baseArcHeight + Math.Abs(fanOffset) * 0.35f) + dir * (fanOffset * 0.25f);
                _flightSlots[slotIndex] = new FlightSlot
                {
                    Active = true,
                    View = view,
                    Start = startPoint,
                    Control = control,
                    End = endPoint,
                    Delay = i * MultiFlightStagger,
                    Elapsed = 0f,
                    Duration = flightDuration,
                    PulseTargetIndex = pulseIndex,
                    PulseTarget = targetRect
                };
            }

            var labelLiftY = Mathf.Clamp(sourceRect.rect.height * 0.42f, 38f, 78f);
            SpawnGrantAmountLabel(startPoint + new Vector2(0f, labelLiftY), amount, kind);
            return true;
        }

        internal void StepShopAnimations(float deltaTime)
        {
            if (this == null || !isActiveAndEnabled) return;
            var dt = Mathf.Clamp(deltaTime, 0f, 0.1f);
            UpdateAmbientLights(dt);
            if (!IsTutorialShopMode)
            {
                UpdateRewardFlights(dt);
                UpdateGrantLabels(dt);
                UpdateTargetPulses(dt);
            }
        }

        internal void ResetShopAnimations(bool clearHistory)
        {
            for (var i = 0; i < _flightSlots.Length; i++)
            {
                _flightSlots[i].Active = false;
                if (_flightSlots[i].View != null) _flightSlots[i].View.gameObject.SetActive(false);
            }

            for (var i = 0; i < _labelSlots.Length; i++)
            {
                _labelSlots[i].Active = false;
                if (_labelSlots[i].View != null) _labelSlots[i].View.gameObject.SetActive(false);
            }

            for (var i = 0; i < _pulseSlots.Length; i++)
            {
                if (_pulseSlots[i].Active && _pulseSlots[i].Target != null)
                {
                    _pulseSlots[i].Target.localScale = _pulseSlots[i].BaseScale;
                }
                _pulseSlots[i].Active = false;
                _pulseSlots[i].Target = null;
            }

            if (clearHistory)
            {
                _playedGrantKeys.Clear();
            }

            RestoreAmbientLightParentVisual();
        }

        private void CleanupShopAnimations()
        {
            ResetShopAnimations(clearHistory: true);
            for (var i = 0; i < _ambientLightViews.Length; i++)
            {
                if (_ambientLightViews[i] != null)
                {
                    DestroyRuntimeObject(_ambientLightViews[i].gameObject);
                    _ambientLightViews[i] = null;
                }
            }
            _ambientLightsInitialized = false;

            if (_rewardAnimLayer != null)
            {
                DestroyRuntimeObject(_rewardAnimLayer.gameObject);
                _rewardAnimLayer = null;
            }
            for (var i = 0; i < _flightSlots.Length; i++) _flightSlots[i].View = null;
            for (var i = 0; i < _labelSlots.Length; i++) _labelSlots[i].View = null;
        }

        private void UpdateAmbientLights(float dt)
        {
            if (_backgroundLightsImage == null || _backgroundLightsImage.sprite == null || _backgroundLightsImage.sprite.texture == null)
                return;

            EnsureAmbientLightZones();
            if (!_ambientLightsInitialized) return;

            // Keep parent Image enabled (preserving tests/references) with transparent tint while 5 independent zones draw.
            if (_backgroundLightsImage.color.a > 0f) _backgroundLightsImage.color = Color.clear;

            _ambientClock += dt;
            var t = _ambientClock;
            for (var i = 0; i < AmbientLightZones.Length; i++)
            {
                var view = _ambientLightViews[i];
                if (view == null) continue;
                var zone = AmbientLightZones[i];
                var wave = 0.50f * Mathf.Sin(t * zone.Freq1 + zone.Phase)
                         + 0.32f * Mathf.Sin(t * zone.Freq2 + zone.Phase * 1.73f)
                         + 0.18f * Mathf.Sin(t * zone.Freq3 + zone.Phase * 0.61f);
                var unit = 0.5f + 0.5f * wave;
                var alpha = Mathf.Lerp(zone.MinAlpha, 1f, unit);
                var warmShift = Mathf.Lerp(0.94f, 1f, unit);
                view.color = new Color(1f, warmShift, 0.88f + 0.12f * warmShift, alpha);
                var scale = 1f + wave * zone.ScaleAmp;
                view.rectTransform.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private void EnsureAmbientLightZones()
        {
            if (_ambientLightsInitialized)
            {
                var valid = true;
                for (var i = 0; i < _ambientLightViews.Length; i++)
                {
                    if (_ambientLightViews[i] == null) { valid = false; break; }
                }
                if (valid) return;
                _ambientLightsInitialized = false;
            }

            if (_backgroundLightsImage == null || _backgroundLightsImage.sprite == null || _backgroundLightsImage.sprite.texture == null)
                return;

            var parent = _backgroundLightsImage.rectTransform;
            var texture = _backgroundLightsImage.sprite.texture;
            for (var i = 0; i < AmbientLightZones.Length; i++)
            {
                var zone = AmbientLightZones[i];
                var existing = parent.Find(zone.Name)?.GetComponent<RawImage>();
                if (existing == null)
                {
                    var go = new GameObject(zone.Name, typeof(RectTransform), typeof(RawImage));
                    go.hideFlags = HideFlags.DontSave;
                    go.layer = parent.gameObject.layer;
                    var rt = go.GetComponent<RectTransform>();
                    rt.SetParent(parent, false);
                    rt.anchorMin = new Vector2(zone.U0, zone.V0);
                    rt.anchorMax = new Vector2(zone.U1, zone.V1);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                    rt.localScale = Vector3.one;
                    existing = go.GetComponent<RawImage>();
                    existing.raycastTarget = false;
                }

                existing.texture = texture;
                existing.uvRect = new Rect(zone.U0, zone.V0, zone.U1 - zone.U0, zone.V1 - zone.V0);
                existing.color = Color.white;
                existing.gameObject.SetActive(true);
                _ambientLightViews[i] = existing;
            }

            _backgroundLightsImage.color = Color.clear;
            _ambientLightsInitialized = true;
        }

        private void RestoreAmbientLightParentVisual()
        {
            if (_backgroundLightsImage != null)
            {
                _backgroundLightsImage.color = _backgroundLightsImage.sprite != null ? Color.white : Color.clear;
            }

            for (var i = 0; i < _ambientLightViews.Length; i++)
            {
                if (_ambientLightViews[i] != null) _ambientLightViews[i].gameObject.SetActive(false);
            }
            _ambientLightsInitialized = false;
        }

        private void UpdateRewardFlights(float dt)
        {
            for (var i = 0; i < _flightSlots.Length; i++)
            {
                if (!_flightSlots[i].Active) continue;
                ref var slot = ref _flightSlots[i];
                if (slot.View == null)
                {
                    slot.Active = false;
                    continue;
                }

                if (slot.Delay > 0f)
                {
                    slot.Delay -= dt;
                    if (slot.Delay > 0f) continue;
                    slot.Elapsed = -slot.Delay;
                    slot.Delay = 0f;
                }
                else
                {
                    slot.Elapsed += dt;
                }

                var rawT = slot.Duration > 0f ? Mathf.Clamp01(slot.Elapsed / slot.Duration) : 1f;
                // Ease-in-out cubic for smooth lift-off and crisp arrival.
                var u = rawT < 0.5f
                    ? 4f * rawT * rawT * rawT
                    : 1f - Mathf.Pow(-2f * rawT + 2f, 3f) * 0.5f;
                var inv = 1f - u;
                var pos = inv * inv * slot.Start + 2f * inv * u * slot.Control + u * u * slot.End;
                slot.View.rectTransform.anchoredPosition = pos;

                var alpha = rawT < 0.14f ? rawT / 0.14f : 1f;
                slot.View.color = new Color(1f, 1f, 1f, alpha);
                var scale = rawT < 0.25f
                    ? Mathf.Lerp(0.65f, 1.06f, rawT / 0.25f)
                    : Mathf.Lerp(1.06f, 0.78f, (rawT - 0.25f) / 0.75f);
                slot.View.rectTransform.localScale = new Vector3(scale, scale, 1f);

                if (rawT >= 1f)
                {
                    slot.Active = false;
                    slot.View.gameObject.SetActive(false);
                    TriggerTargetPulse(slot.PulseTargetIndex, slot.PulseTarget);
                }
            }
        }

        private void UpdateGrantLabels(float dt)
        {
            for (var i = 0; i < _labelSlots.Length; i++)
            {
                if (!_labelSlots[i].Active) continue;
                ref var slot = ref _labelSlots[i];
                if (slot.View == null)
                {
                    slot.Active = false;
                    continue;
                }

                slot.Elapsed += dt;
                var t = slot.Duration > 0f ? Mathf.Clamp01(slot.Elapsed / slot.Duration) : 1f;
                var lift = 52f * (1f - (1f - t) * (1f - t));
                slot.View.rectTransform.anchoredPosition = new Vector2(slot.Start.x, slot.Start.y + lift);
                var alpha = t < 0.15f ? t / 0.15f : t > 0.65f ? 1f - (t - 0.65f) / 0.35f : 1f;
                var color = slot.View.color;
                color.a = Mathf.Clamp01(alpha);
                slot.View.color = color;

                if (t >= 1f)
                {
                    slot.Active = false;
                    slot.View.gameObject.SetActive(false);
                }
            }
        }

        private void UpdateTargetPulses(float dt)
        {
            for (var i = 0; i < _pulseSlots.Length; i++)
            {
                if (!_pulseSlots[i].Active) continue;
                ref var pulse = ref _pulseSlots[i];
                if (pulse.Target == null)
                {
                    pulse.Active = false;
                    continue;
                }

                pulse.Elapsed += dt;
                var t = pulse.Duration > 0f ? Mathf.Clamp01(pulse.Elapsed / pulse.Duration) : 1f;
                if (t >= 1f)
                {
                    pulse.Target.localScale = pulse.BaseScale;
                    pulse.Active = false;
                    pulse.Target = null;
                }
                else
                {
                    var boost = 1f + TargetPulseScaleBoost * Mathf.Sin(Mathf.PI * t);
                    pulse.Target.localScale = pulse.BaseScale * boost;
                }
            }
        }

        private void TriggerTargetPulse(int index, RectTransform target)
        {
            if (target == null || index < 0 || index >= _pulseSlots.Length) return;
            ref var pulse = ref _pulseSlots[index];
            if (!pulse.Active || pulse.Target != target)
            {
                // Restore any previously pulsing target in this slot before switching.
                if (pulse.Active && pulse.Target != null) pulse.Target.localScale = pulse.BaseScale;
                pulse.BaseScale = target.localScale;
                pulse.Target = target;
            }
            pulse.Active = true;
            pulse.Elapsed = 0f;
            pulse.Duration = TargetPulseDuration;
        }

        private bool ResolveFlightEndpoints(
            ShopRewardGrantKind kind,
            out RectTransform sourceRect,
            out RectTransform targetRect,
            out int pulseIndex,
            out Sprite iconSprite)
        {
            sourceRect = null;
            targetRect = null;
            pulseIndex = -1;
            iconSprite = null;

            var wallet = _accountText != null ? _accountText.GetComponent<AccountWalletView>() : null;
            if (wallet == null) return false;

            switch (kind)
            {
                case ShopRewardGrantKind.Ticket:
                    sourceRect = TicketArtworkImage != null ? TicketArtworkImage.rectTransform : null;
                    targetRect = wallet.TicketIcon != null ? wallet.TicketIcon.rectTransform : null;
                    pulseIndex = 0;
                    iconSprite = ResolveCachedTicketSprite(wallet);
                    break;
                case ShopRewardGrantKind.RewardedAdTicket:
                    sourceRect = RewardedArtworkImage != null ? RewardedArtworkImage.rectTransform : null;
                    targetRect = wallet.TicketIcon != null ? wallet.TicketIcon.rectTransform : null;
                    pulseIndex = 0;
                    iconSprite = ResolveCachedTicketSprite(wallet);
                    break;
                case ShopRewardGrantKind.GeneralPack:
                    sourceRect = CardPackArtworkImage != null ? CardPackArtworkImage.rectTransform : null;
                    targetRect = wallet.GeneralPackIcon != null ? wallet.GeneralPackIcon.rectTransform : null;
                    pulseIndex = 1;
                    iconSprite = ResolveCachedPackSprite(wallet);
                    break;
                case ShopRewardGrantKind.Stardust:
                    sourceRect = StardustArtworkImage != null ? StardustArtworkImage.rectTransform : null;
                    targetRect = wallet.StardustIcon != null ? wallet.StardustIcon.rectTransform : null;
                    pulseIndex = 2;
                    iconSprite = ResolveCachedStardustSprite(wallet);
                    break;
                default:
                    return false;
            }

            return sourceRect != null && targetRect != null && iconSprite != null &&
                   sourceRect.gameObject.activeInHierarchy && targetRect.gameObject.activeInHierarchy;
        }

        private Sprite ResolveCachedTicketSprite(AccountWalletView wallet)
        {
            if (_cachedTicketFlightSprite == null)
                _cachedTicketFlightSprite = wallet?.TicketIcon?.sprite ?? Resources.Load<Sprite>(AccountWalletView.TicketResourcePath);
            return _cachedTicketFlightSprite;
        }

        private Sprite ResolveCachedPackSprite(AccountWalletView wallet)
        {
            if (_cachedPackFlightSprite == null)
                _cachedPackFlightSprite = wallet?.GeneralPackIcon?.sprite ?? CardPackArtworkImage?.sprite ?? LoadShopSprite(CardPackProductArtResourcePath);
            return _cachedPackFlightSprite;
        }

        private Sprite ResolveCachedStardustSprite(AccountWalletView wallet)
        {
            if (_cachedStardustFlightSprite == null)
                _cachedStardustFlightSprite = wallet?.StardustIcon?.sprite ?? Resources.Load<Sprite>(AccountWalletView.StardustResourcePath);
            return _cachedStardustFlightSprite;
        }

        private void EnsureRewardAnimationLayer()
        {
            if (_rewardAnimLayer != null) return;
            var root = transform as RectTransform;
            if (root == null) return;
            var go = new GameObject("ShopRewardAnimationLayer", typeof(RectTransform));
            go.hideFlags = HideFlags.DontSave;
            go.layer = root.gameObject.layer;
            _rewardAnimLayer = go.GetComponent<RectTransform>();
            _rewardAnimLayer.SetParent(root, false);
            _rewardAnimLayer.anchorMin = Vector2.zero;
            _rewardAnimLayer.anchorMax = Vector2.one;
            _rewardAnimLayer.offsetMin = Vector2.zero;
            _rewardAnimLayer.offsetMax = Vector2.zero;
            _rewardAnimLayer.localScale = Vector3.one;
            OrderRewardAnimationLayer();
        }

        private void OrderRewardAnimationLayer()
        {
            if (_rewardAnimLayer == null) return;
            if (_purchaseShade != null && _purchaseShade.parent == _rewardAnimLayer.parent)
            {
                var dialogIndex = _purchaseShade.GetSiblingIndex();
                _rewardAnimLayer.SetSiblingIndex(Mathf.Max(0, dialogIndex - 1));
                if (_rewardAnimLayer.GetSiblingIndex() >= _purchaseShade.GetSiblingIndex())
                {
                    _purchaseShade.SetAsLastSibling();
                }
            }
            else
            {
                _rewardAnimLayer.SetAsLastSibling();
            }
        }

        private int AcquireFlightSlot()
        {
            var oldestIndex = 0;
            var maxProgress = -1f;
            for (var i = 0; i < _flightSlots.Length; i++)
            {
                if (!_flightSlots[i].Active) return i;
                var progress = _flightSlots[i].Elapsed - _flightSlots[i].Delay;
                if (progress > maxProgress)
                {
                    maxProgress = progress;
                    oldestIndex = i;
                }
            }
            return oldestIndex;
        }

        private Image EnsureFlightView(int slotIndex)
        {
            if (_flightSlots[slotIndex].View != null) return _flightSlots[slotIndex].View;
            var go = new GameObject("RewardFlightIcon_" + slotIndex, typeof(RectTransform), typeof(Image));
            go.hideFlags = HideFlags.DontSave;
            go.layer = _rewardAnimLayer.gameObject.layer;
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(_rewardAnimLayer, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(FlightIconBaseSize, FlightIconBaseSize);
            var img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            go.SetActive(false);
            _flightSlots[slotIndex].View = img;
            return img;
        }

        private void SpawnGrantAmountLabel(Vector2 startPoint, int amount, ShopRewardGrantKind kind)
        {
            var slotIndex = AcquireLabelSlot();
            var label = EnsureLabelView(slotIndex);
            label.text = "+" + amount.ToString("N0", CultureInfo.InvariantCulture);
            var color = kind == ShopRewardGrantKind.Stardust
                ? new Color32(0xFF, 0xE1, 0x6B, 0xFF)
                : kind == ShopRewardGrantKind.GeneralPack
                    ? new Color32(0x9C, 0xE2, 0xFF, 0xFF)
                    : new Color32(0xC2, 0xF5, 0xC8, 0xFF);
            label.color = new Color(color.r / 255f, color.g / 255f, color.b / 255f, 0f);
            label.rectTransform.anchoredPosition = startPoint;
            label.gameObject.SetActive(true);
            label.transform.SetAsLastSibling();

            _labelSlots[slotIndex] = new LabelSlot
            {
                Active = true,
                View = label,
                Start = startPoint,
                Elapsed = 0f,
                Duration = GrantLabelDuration
            };
        }

        private int AcquireLabelSlot()
        {
            var oldestIndex = 0;
            var maxElapsed = -1f;
            for (var i = 0; i < _labelSlots.Length; i++)
            {
                if (!_labelSlots[i].Active) return i;
                if (_labelSlots[i].Elapsed > maxElapsed)
                {
                    maxElapsed = _labelSlots[i].Elapsed;
                    oldestIndex = i;
                }
            }
            return oldestIndex;
        }

        private Text EnsureLabelView(int slotIndex)
        {
            if (_labelSlots[slotIndex].View != null) return _labelSlots[slotIndex].View;
            var go = new GameObject("RewardGrantAmount_" + slotIndex, typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.hideFlags = HideFlags.DontSave;
            go.layer = _rewardAnimLayer.gameObject.layer;
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(_rewardAnimLayer, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(180f, 52f);
            var text = go.GetComponent<Text>();
            text.font = NoticeTheme.Font ?? (_titleText != null && _titleText.font != null
                ? _titleText.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            text.fontSize = 30;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;
            var shadow = go.GetComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(2f, -2f);
            go.SetActive(false);
            _labelSlots[slotIndex].View = text;
            return text;
        }

        private bool TryGetVisualCenterInLayer(RectTransform target, out Vector2 localPoint)
        {
            localPoint = Vector2.zero;
            if (target == null || _rewardAnimLayer == null) return false;

            target.GetWorldCorners(_animCornerBuffer);
            var worldCenter = (_animCornerBuffer[0] + _animCornerBuffer[2]) * 0.5f;

            var srcCanvas = target.GetComponentInParent<Canvas>();
            var srcRoot = srcCanvas != null ? srcCanvas.rootCanvas : null;
            var dstCanvas = _rewardAnimLayer.GetComponentInParent<Canvas>();
            var dstRoot = dstCanvas != null ? dstCanvas.rootCanvas : null;

            // Fast exact path when both RectTransforms share the same WorldSpace/Overlay canvas hierarchy.
            if (srcRoot != null && srcRoot == dstRoot && srcRoot.renderMode == RenderMode.WorldSpace)
            {
                var local3 = _rewardAnimLayer.InverseTransformPoint(worldCenter);
                localPoint = new Vector2(local3.x, local3.y);
                return true;
            }

            var srcCam = srcRoot != null && srcRoot.renderMode != RenderMode.ScreenSpaceOverlay ? srcRoot.worldCamera : null;
            var dstCam = dstRoot != null && dstRoot.renderMode != RenderMode.ScreenSpaceOverlay ? dstRoot.worldCamera : null;
            var screenPoint = RectTransformUtility.WorldToScreenPoint(srcCam, worldCenter);
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_rewardAnimLayer, screenPoint, dstCam, out localPoint);
        }

        private static void DestroyRuntimeObject(GameObject target)
        {
            if (target == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }
    }
}
