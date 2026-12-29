using System;
using System.Collections;
using System.Collections.Generic;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    // Presentation polish for the landscape card window (user 2026-12-02): unit auto-fit with a ground shadow,
    // open/slide transitions, the upgrade-success celebration and a transient status line. Visual only:
    // every upgrade is still decided by the server (or the local tutorial practice) before anything plays.
    public sealed partial class OwnedCardsSceneController
    {
        // Stage-height units: ground line above the triangle base, body height target, cell-size cap.
        private const float IdleGroundLine = .08f;
        private const float IdleTargetBodyHeight = .6f;
        private const float IdleMaxBodyWidth = .82f;
        private const float IdleMaxCellScale = 3f;
        private const float StatusVisibleSeconds = 3f;
        private const string UpgradeSoundResourcePath = "Project333/Audio/Common/AttackIncrease";
        internal const string BonusTextColorHex = "#7CFF7C";
        private static readonly Color BonusTextColor = new Color(.49f, 1f, .49f, 1f);
        private static readonly Color UpgradeFlashColor = new Color(.45f, 1f, .5f, .55f);

        private static Dictionary<string, Rect> s_idleBodyBounds;
        private RectTransform _detailIdleShadow;
        private Coroutine _detailPanelAnimation;
        private Coroutine _upgradeCelebration;
        private Coroutine _levelUpButtonPress;
        private readonly List<Text> _upgradeFloatTexts = new List<Text>();
        private float _detailStatusVisibleUntil;
        private AudioSource _upgradeSoundSource;
        private AudioClip _upgradeSoundClip;

        // ---- Unit auto-fit -------------------------------------------------------------------------------

        private void LayoutDetailIdleVisual(RuntimeAnimatorController controller, string cardId)
        {
            if (_detailIdleImage == null || _detailTriangleRoot == null) return;
            var idle = _detailIdleImage.rectTransform;
            if (!TryGetIdleBodyBounds(controller != null ? controller.name : null, cardId, out var body))
            {
                Region(idle, .14f, .02f, .86f, .74f);
                SetDetailIdleShadow(false, 0f);
                return;
            }

            var stage = _detailTriangleRoot.rect;
            var aspect = stage.width > 1f && stage.height > 1f ? stage.width / stage.height : 1.11f;
            // Every unit's Idle body takes the same share of the triangle, limited by its width.
            var cellHeight = Mathf.Min(IdleTargetBodyHeight / Mathf.Max(.01f, body.height),
                IdleMaxBodyWidth * aspect / Mathf.Max(.01f, body.width), IdleMaxCellScale);
            var cellWidth = cellHeight / aspect;
            var bottom = IdleGroundLine - body.y * cellHeight;
            var left = .5f - (body.x + body.width * .5f) * cellWidth;
            idle.anchorMin = new Vector2(left, bottom);
            idle.anchorMax = new Vector2(left + cellWidth, bottom + cellHeight);
            idle.pivot = new Vector2(.5f, .5f);
            idle.offsetMin = Vector2.zero;
            idle.offsetMax = Vector2.zero;
            SetDetailIdleShadow(true, Mathf.Clamp(body.width * cellWidth * 1.15f, .18f, .75f));
        }

        private void SetDetailIdleShadow(bool visible, float width)
        {
            if (_detailIdleShadow == null) return;
            _detailIdleShadow.gameObject.SetActive(visible);
            if (visible) Region(_detailIdleShadow, .5f - width * .5f, IdleGroundLine - .035f, .5f + width * .5f, IdleGroundLine + .035f);
        }

        // Union of the Idle frames' opaque bounds (normalized to the 512 cell) from the shared BodyBounds metadata.
        internal static bool TryGetIdleBodyBounds(string controllerName, string cardId, out Rect bounds)
        {
            if (s_idleBodyBounds == null) s_idleBodyBounds = BuildIdleBodyBounds();
            foreach (var name in new[] { controllerName, cardId })
            {
                if (string.IsNullOrEmpty(name)) continue;
                if (s_idleBodyBounds.TryGetValue(name, out bounds) ||
                    s_idleBodyBounds.TryGetValue("unit:Assets/Unit/" + name, out bounds)) return true;
            }

            bounds = default;
            return false;
        }

        private static Dictionary<string, Rect> BuildIdleBodyBounds()
        {
            var idle = new Dictionary<string, Rect>(StringComparer.Ordinal);
            var any = new Dictionary<string, Rect>(StringComparer.Ordinal);
            var asset = Resources.Load<StatusSpriteBoundsAsset>(ActionDebuffStatusVfx.BoundsResourcePath);
            if (asset != null && asset.Entries != null)
            {
                foreach (var entry in asset.Entries)
                {
                    if (entry == null || string.IsNullOrEmpty(entry.VisualKey)) continue;
                    var rect = entry.NormalizedBounds;
                    if (rect.width <= 0f || rect.height <= 0f || rect.width >= .98f && rect.height >= .98f) continue;
                    Union(any, entry.VisualKey, rect);
                    if (string.Equals(entry.TextureName, "Idle", StringComparison.OrdinalIgnoreCase))
                        Union(idle, entry.VisualKey, rect);
                }
            }

            foreach (var pair in any)
                if (!idle.ContainsKey(pair.Key)) idle[pair.Key] = pair.Value;
            return idle;
        }

        private static void Union(Dictionary<string, Rect> map, string key, Rect rect)
        {
            if (map.TryGetValue(key, out var existing))
                rect = Rect.MinMaxRect(Mathf.Min(existing.xMin, rect.xMin), Mathf.Min(existing.yMin, rect.yMin),
                    Mathf.Max(existing.xMax, rect.xMax), Mathf.Max(existing.yMax, rect.yMax));
            map[key] = rect;
        }

        // ---- Tap: play the attack once ------------------------------------------------------------------

        private Coroutine _detailTapAnimation;

        // Returns the played state name, or null when nothing can play (spell, Edit Mode, missing state).
        private string PlayDetailTapAnimation()
        {
            if (!CanAnimateDetail || _detailModel == null || _detailIdleAnimator == null ||
                _detailIdleAnimator.runtimeAnimatorController == null || !_detailIdleAnimator.isActiveAndEnabled) return null;
            // Units only (user 2026-12-02): buildings and spells ignore a short tap.
            var state = _detailModel.Kind == OwnedCardDetailKind.Unit ? "Attack" : null;
            if (state == null || !_detailIdleAnimator.HasState(0, Animator.StringToHash(state))) return null;
            if (_detailTapAnimation != null) StopCoroutine(_detailTapAnimation);
            _detailIdleAnimator.Play(state, 0, 0f);
            _detailTapAnimation = StartCoroutine(ReturnDetailToIdle(_detailIdleAnimator.runtimeAnimatorController, ClipLength(state)));
            return state;
        }

        private float ClipLength(string state)
        {
            var clips = _detailIdleAnimator.runtimeAnimatorController.animationClips;
            if (clips != null)
                foreach (var clip in clips)
                    if (clip != null && string.Equals(clip.name, state, StringComparison.OrdinalIgnoreCase)) return Mathf.Max(.1f, clip.length);
            return .6f;
        }

        private IEnumerator ReturnDetailToIdle(RuntimeAnimatorController controller, float seconds)
        {
            var end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end) yield return null;
            _detailTapAnimation = null;
            // Skip if another card (controller) was shown meanwhile; its own binding already started Idle.
            if (_detailIdleAnimator == null || _detailIdleAnimator.runtimeAnimatorController != controller) yield break;
            var idle = Animator.StringToHash(IdleStateName);
            if (_detailIdleAnimator.HasState(0, idle)) _detailIdleAnimator.Play(idle, 0, 0f);
        }

        // ---- Open / card-switch transition --------------------------------------------------------------

        private bool CanAnimateDetail => UnityEngine.Application.isPlaying && gameObject.activeInHierarchy;

        private void PlayDetailPanelEntrance(float fromScale, float fromOffsetX, float fromAlpha)
        {
            StopDetailPanelAnimation();
            if (_detailPanelRoot == null || !CanAnimateDetail) return;
            _detailPanelAnimation = StartCoroutine(AnimateDetailPanel(fromScale, fromOffsetX, fromAlpha));
        }

        private IEnumerator AnimateDetailPanel(float fromScale, float fromOffsetX, float fromAlpha)
        {
            var group = GalleryComponent<CanvasGroup>(_detailPanelRoot);
            var basePosition = DetailPanelBasePosition();
            const float duration = .16f;
            var start = Time.unscaledTime;
            while (true)
            {
                var t = Mathf.Clamp01((Time.unscaledTime - start) / duration);
                var eased = 1f - (1f - t) * (1f - t) * (1f - t);
                _detailPanelRoot.localScale = Vector3.one * Mathf.Lerp(fromScale, 1f, eased);
                _detailPanelRoot.anchoredPosition = basePosition + new Vector2(Mathf.Lerp(fromOffsetX, 0f, eased), 0f);
                group.alpha = Mathf.Lerp(fromAlpha, 1f, eased);
                if (t >= 1f) break;
                yield return null;
            }

            _detailPanelAnimation = null;
            ResetDetailPanelPose();
        }

        private Vector2 DetailPanelBasePosition()
        {
            var available = ((RectTransform)transform).rect.size;
            return IsTutorialCollectionMode ? new Vector2(0f, available.y * .055f) : Vector2.zero;
        }

        private void StopDetailPanelAnimation()
        {
            if (_detailPanelAnimation != null) StopCoroutine(_detailPanelAnimation);
            _detailPanelAnimation = null;
            ResetDetailPanelPose();
        }

        private void ResetDetailPanelPose()
        {
            if (_detailPanelRoot == null) return;
            _detailPanelRoot.localScale = Vector3.one;
            _detailPanelRoot.anchoredPosition = DetailPanelBasePosition();
            var group = _detailPanelRoot.GetComponent<CanvasGroup>();
            if (group != null) group.alpha = 1f;
        }

        // ---- Level Up press and success celebration -----------------------------------------------------

        private void PlayLevelUpButtonPress()
        {
            if (_upgradeButton == null) return;
            if (_levelUpButtonPress != null) StopCoroutine(_levelUpButtonPress);
            _levelUpButtonPress = null;
            var rect = (RectTransform)_upgradeButton.transform;
            rect.localScale = Vector3.one;
            if (CanAnimateDetail) _levelUpButtonPress = StartCoroutine(AnimateLevelUpButtonPress(rect));
        }

        private IEnumerator AnimateLevelUpButtonPress(RectTransform rect)
        {
            const float duration = .18f;
            var start = Time.unscaledTime;
            while (true)
            {
                var t = Mathf.Clamp01((Time.unscaledTime - start) / duration);
                rect.localScale = Vector3.one * (t < .4f ? Mathf.Lerp(1f, .92f, t / .4f) : Mathf.Lerp(.92f, 1f, (t - .4f) / .6f));
                if (t >= 1f) break;
                yield return null;
            }

            rect.localScale = Vector3.one;
            _levelUpButtonPress = null;
        }

        // Called only after the server (or the tutorial practice) has confirmed the new level.
        private void PlayUpgradeCelebration(OwnedCardDetailModel before, OwnedCardDetailModel after)
        {
            StopUpgradeCelebration();
            if (before == null || after == null || after.UpgradeLevel <= before.UpgradeLevel) return;
            PlayUpgradeSound();
            if (!CanAnimateDetail) return;
            var indices = new List<int>();
            var deltas = new List<int>();
            for (var i = 0; i < after.StatCells.Count && i < before.StatCells.Count && i < _detailStatCells.Count; i++)
            {
                if (after.StatCells[i].Label != before.StatCells[i].Label ||
                    !int.TryParse(after.StatCells[i].Value, out var now) ||
                    !int.TryParse(before.StatCells[i].Value, out var was) || now <= was) continue;
                indices.Add(i);
                deltas.Add(now - was);
            }

            var fromCopyProgress = before.ShowsCopyProgressBar ? Mathf.Clamp01(before.CopyProgress) : 0f;
            var toCopyProgress = after.ShowsCopyProgressBar ? Mathf.Clamp01(after.CopyProgress) : 0f;
            var animateBar = after.ShowsCopyProgressBar && Mathf.Abs(toCopyProgress - fromCopyProgress) > 0.005f;
            _upgradeCelebration = StartCoroutine(AnimateUpgradeCelebration(indices, deltas, fromCopyProgress, toCopyProgress, animateBar));
        }

        private IEnumerator AnimateUpgradeCelebration(List<int> indices, List<int> deltas,
            float fromCopyProgress, float toCopyProgress, bool animateCopyBar)
        {
            var floats = new List<Text>(indices.Count);
            for (var k = 0; k < indices.Count; k++)
                floats.Add(ShowUpgradeFloat(_detailStatCells[indices[k]].Root, "+" + deltas[k]));
            var earnedStarIndex = _detailModel != null ? _detailModel.UpgradeLevel - 1 : -1;
            if (_detailUpgradeWaveRoot != null) _detailUpgradeWaveRoot.gameObject.SetActive(true);
            const float duration = .85f;
            var start = Time.unscaledTime;
            while (true)
            {
                var t = Mathf.Clamp01((Time.unscaledTime - start) / duration);
                var pop = t < .25f ? Mathf.Lerp(1f, 1.4f, t / .25f) : Mathf.Lerp(1.4f, 1f, Mathf.Clamp01((t - .25f) / .35f));
                // Newly earned star pops cleanly from small -> overshoot -> settled (Stage 5 #29).
                var starPop = t < .22f
                    ? Mathf.Lerp(.45f, 1.65f, t / .22f)
                    : Mathf.Lerp(1.65f, 1f, Mathf.Clamp01((t - .22f) / .32f));
                if (_detailLevelText != null) _detailLevelText.rectTransform.localScale = Vector3.one * pop;
                if (_detailLevelStars != null && earnedStarIndex >= 0 && earnedStarIndex < _detailLevelStars.Length && _detailLevelStars[earnedStarIndex] != null)
                    _detailLevelStars[earnedStarIndex].rectTransform.localScale = Vector3.one * starPop;

                // Consumed copy-bar transition after server-confirmed upgrade (Stage 5 #29).
                if (animateCopyBar && _detailCopyProgressFill != null && _detailCopyProgressRoot != null)
                {
                    var barT = Mathf.Clamp01(t / .45f);
                    var easedBar = 1f - (1f - barT) * (1f - barT);
                    var p = Mathf.Lerp(fromCopyProgress, toCopyProgress, easedBar);
                    var trackWidth = _detailCopyProgressRoot.rect.width;
                    var minSliver = trackWidth > 1f ? Mathf.Min(1f, 14f / trackWidth) : .04f;
                    _detailCopyProgressFill.anchorMax = new Vector2(p > 0f ? Mathf.Max(p, minSliver) : 0f, 1f);
                    _detailCopyProgressFill.gameObject.SetActive(p > 0f);
                }

                UpdateDetailUpgradeWave(t);
                var flash = Mathf.Sin(Mathf.Clamp01(t / .75f) * Mathf.PI);
                var cellScale = 1f + flash * .06f;
                for (var k = 0; k < indices.Count; k++)
                {
                    var cellRoot = _detailStatCells[indices[k]].Root;
                    cellRoot.localScale = Vector3.one * cellScale;
                    var image = cellRoot.GetComponent<Image>();
                    if (image != null) image.color = Color.Lerp(DetailCellColor, UpgradeFlashColor, flash);
                    var label = floats[k];
                    label.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(0f, 46f, t));
                    var color = label.color;
                    color.a = 1f - Mathf.Clamp01((t - .45f) / .55f);
                    label.color = color;
                }

                if (t >= 1f) break;
                yield return null;
            }

            _upgradeCelebration = null;
            ResetUpgradeCelebrationVisuals();
        }

        private void UpdateDetailUpgradeWave(float t)
        {
            if (_detailUpgradeWaveRoot == null) return;
            UpdateWaveRing(_detailUpgradeWavePrimary, t, 0f, .82f, .35f, 1.38f, 44f);
            UpdateWaveRing(_detailUpgradeWaveSecondary, t, .14f, .86f, .28f, 1.24f, 58f);
            if (_detailUpgradeWaveGlow != null)
            {
                var glowAlpha = Mathf.Sin(Mathf.Clamp01(t / .85f) * Mathf.PI) * .55f;
                var c = _detailUpgradeWaveGlow.color;
                c.a = glowAlpha;
                _detailUpgradeWaveGlow.color = c;
                _detailUpgradeWaveGlow.rectTransform.localScale = Vector3.one * Mathf.Lerp(.75f, 1.18f, t);
            }
        }

        private static void UpdateWaveRing(Image ring, float t, float delay, float span, float fromScale, float toScale, float riseY)
        {
            if (ring == null) return;
            var local = Mathf.Clamp01((t - delay) / Mathf.Max(.01f, span));
            var active = t >= delay && local < 1f;
            ring.gameObject.SetActive(active);
            if (!active) return;
            var eased = 1f - (1f - local) * (1f - local);
            ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(fromScale, toScale, eased);
            ring.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(-8f, riseY, eased));
            var alpha = local < .2f ? local / .2f : 1f - (local - .2f) / .8f;
            var color = ring.color;
            color.a = Mathf.Clamp01(alpha) * .88f;
            ring.color = color;
        }

        private Text ShowUpgradeFloat(RectTransform cell, string text)
        {
            var label = DetailLabel(cell, "UpgradeFloat", 32, TextAnchor.MiddleRight);
            Region(label.rectTransform, .45f, .04f, .95f, .6f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.color = BonusTextColor;
            label.text = text;
            label.gameObject.SetActive(true);
            if (!_upgradeFloatTexts.Contains(label)) _upgradeFloatTexts.Add(label);
            return label;
        }

        private void StopUpgradeCelebration()
        {
            if (_upgradeCelebration != null) StopCoroutine(_upgradeCelebration);
            _upgradeCelebration = null;
            ResetUpgradeCelebrationVisuals();
        }

        private void ResetUpgradeCelebrationVisuals()
        {
            if (_detailLevelText != null) _detailLevelText.rectTransform.localScale = Vector3.one;
            if (_detailLevelStars != null)
            {
                for (var i = 0; i < _detailLevelStars.Length; i++)
                    if (_detailLevelStars[i] != null) _detailLevelStars[i].rectTransform.localScale = Vector3.one;
            }
            if (_detailUpgradeWaveRoot != null) _detailUpgradeWaveRoot.gameObject.SetActive(false);
            foreach (var cell in _detailStatCells)
            {
                if (cell.Root != null) cell.Root.localScale = Vector3.one;
                var image = cell.Root != null ? cell.Root.GetComponent<Image>() : null;
                if (image != null) image.color = DetailCellColor;
            }

            if (_detailModel != null && _detailCopyProgressFill != null && _detailCopyProgressRoot != null && _detailModel.ShowsCopyProgressBar)
            {
                var trackWidth = _detailCopyProgressRoot.rect.width;
                var minSliver = trackWidth > 1f ? Mathf.Min(1f, 14f / trackWidth) : .04f;
                var p = Mathf.Clamp01(_detailModel.CopyProgress);
                _detailCopyProgressFill.anchorMax = new Vector2(p > 0f ? Mathf.Max(p, minSliver) : 0f, 1f);
                _detailCopyProgressFill.gameObject.SetActive(p > 0f);
            }

            foreach (var label in _upgradeFloatTexts)
                if (label != null) label.gameObject.SetActive(false);
        }

        private void PlayUpgradeSound()
        {
            if (!UnityEngine.Application.isPlaying) return;
            if (_upgradeSoundClip == null) _upgradeSoundClip = Resources.Load<AudioClip>(UpgradeSoundResourcePath);
            if (_upgradeSoundClip == null) return;
            if (_upgradeSoundSource == null)
            {
                var player = new GameObject("UpgradeSuccessSound");
                player.transform.SetParent(transform, false);
                _upgradeSoundSource = player.AddComponent<AudioSource>();
                _upgradeSoundSource.playOnAwake = false;
                _upgradeSoundSource.spatialBlend = 0f;
            }

            // Registration applies master/effects volume once; the source volume is never rewritten afterwards.
            After333SoundEffects.PlayOneShot(_upgradeSoundSource, _upgradeSoundClip);
        }

        // ---- Transient status line ----------------------------------------------------------------------

        private void MarkDetailStatusShown()
        {
            _detailStatusVisibleUntil = Time.unscaledTime + StatusVisibleSeconds;
            RefreshDetailStatusVisibility();
        }

        // Shown while a request is in flight, otherwise for a few seconds after a message (user 2026-12-02).
        private void RefreshDetailStatusVisibility()
        {
            if (_detailStatusText == null) return;
            var busy = _isUpgradingCard || _isRefreshing;
            var remaining = _detailStatusVisibleUntil - Time.unscaledTime;
            var alpha = string.IsNullOrEmpty(_detailStatusText.text) ? 0f
                : busy ? 1f
                : Mathf.Clamp01(remaining / .5f);
            var color = DetailMutedTextColor;
            color.a *= alpha;
            _detailStatusText.color = color;
        }
    }
}
