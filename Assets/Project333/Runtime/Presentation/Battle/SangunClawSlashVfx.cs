using System;
using System.Collections;
using System.Collections.Generic;
using Project333.Runtime.Domain.Cards;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    [DisallowMultipleComponent]
    public sealed class SangunClawSlashVfx : MonoBehaviour
    {
        public const string SheetResourcePath = "Project333/Presentation/Sangun/ClawSlashSheet";
        public const string WerewolfSheetResourcePath = "Project333/Presentation/Werewolf/ClawSlashSheet";
        public const string WhiteDiagonalSlashSheetResourcePath = "Project333/Presentation/Common/WhiteDiagonalSlashSheet";
        public const string CommonFistImpactSheetResourcePath = "Project333/Presentation/Common/CommonFistImpactSheet";
        public const string HeroHolySlashSheetResourcePath = "Project333/Presentation/Hero/HeroHolySlashSheet";
        public const string DemonicSwordSlashSheetResourcePath = "Project333/Presentation/DemonicSword/DemonicSwordSlashSheet";
        public const string LightsaberSlashSheetResourcePath = "Project333/Presentation/Lightsaber/LightsaberSlashSheet";
        public const string A112BeamSlashSheetResourcePath = "Project333/Presentation/A-112/BeamSlashSheet";
        public const string CerberusBiteSheetResourcePath = "Project333/Presentation/Cerberus/BiteSheet";
        public const int FrameCount = 6;
        public const int CommonFistImpactFrameCount = 7;
        public const int CerberusBiteFrameCount = 4;
        public const float DurationSeconds = 0.5f;
        public const float WerewolfDurationSeconds = 0.42f;
        public const float WhiteDiagonalSlashDurationSeconds = 0.34f;
        public const float WhiteDiagonalSlashBaseSize = 110f;
        public const float CommonFistImpactDurationSeconds = 0.42f;
        public const float CommonFistImpactBaseSize = 118f;
        public const float HeroHolySlashDurationSeconds = 0.38f;
        public const float HeroHolySlashBaseSize = 132f;
        public const float DemonicSwordSlashDurationSeconds = 0.38f;
        public const float DemonicSwordSlashBaseSize = 132f;
        public const float LightsaberSlashDurationSeconds = 0.36f;
        public const float LightsaberSlashBaseSize = 132f;
        public const float A112BeamSlashDurationSeconds = 0.36f;
        public const float A112BeamSlashBaseSize = 132f;
        public const float CerberusBiteDurationSeconds = 0.5f;
        public const float CerberusBiteBaseSize = 132f;

        public static bool UsesHeroHolySlashVfx(string cardId, string equippedWeaponCardId = null)
        {
            return cardId == HeroRules.CardId ||
                   (string.Equals(cardId, "master", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(equippedWeaponCardId, HolySwordRules.CardId, StringComparison.Ordinal));
        }

        public static bool UsesDemonicSwordSlashVfx(string cardId, string equippedWeaponCardId = null)
        {
            return string.Equals(cardId, "master", StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(equippedWeaponCardId, DemonicSwordRules.CardId, StringComparison.Ordinal);
        }

        public static bool UsesLightsaberSlashVfx(string cardId, string equippedWeaponCardId = null)
        {
            return string.Equals(cardId, "master", StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(equippedWeaponCardId, LightsaberRules.CardId, StringComparison.Ordinal);
        }

        public static bool UsesWhiteDiagonalSlashVfx(string cardId)
        {
            return cardId == "Goblin" ||
                   cardId == "OrcWarrior" ||
                   cardId == "OrcBerserker" ||
                   cardId == "OrcChieftain" ||
                   cardId == "OrcWarchief" ||
                   cardId == "ShaolinAbbot" ||
                   cardId == "GoldMiner" ||
                   cardId == "GaebangBeggar" ||
                   string.Equals(cardId, "master", StringComparison.OrdinalIgnoreCase);
        }

        public static bool UsesCommonFistImpactVfx(string cardId)
        {
            return cardId == "Shaolin_1st_Disciple" ||
                   cardId == "Emei_1st_Disciple" ||
                   cardId == "A-111" ||
                   cardId == "Skeleton";
        }

        private static readonly Dictionary<string, Sprite[]> CachedFramesByPath = new Dictionary<string, Sprite[]>();

        private RectTransform _root;
        private readonly Image[] _impacts = new Image[2];
        private readonly Coroutine[] _strikes = new Coroutine[2];
        private int _generation;

        public static IReadOnlyList<Sprite> ImpactFrames => GetFrames(SheetResourcePath);

        public static IReadOnlyList<Sprite> GetFrames(string sheetResourcePath, int frameCount = FrameCount)
        {
            if (string.IsNullOrWhiteSpace(sheetResourcePath))
            {
                return null;
            }

            if (!CachedFramesByPath.TryGetValue(sheetResourcePath, out var frames))
            {
                var texture = Resources.Load<Texture2D>(sheetResourcePath);
                if (texture != null)
                {
                    frames = SliceFrames(texture, frameCount);
                    CachedFramesByPath[sheetResourcePath] = frames;
                }
            }

            return frames;
        }

        internal static Sprite[] SliceFrames(Texture2D texture, int columns)
        {
            var frames = new Sprite[columns];
            var width = (float)texture.width / columns;
            var height = (float)texture.height;
            for (var i = 0; i < columns; i++)
            {
                frames[i] = Sprite.Create(
                    texture,
                    new Rect(i * width, 0f, width, height),
                    new Vector2(0.5f, 0.5f),
                    100f,
                    0,
                    SpriteMeshType.FullRect);
                frames[i].name = texture.name + "_" + i;
                frames[i].hideFlags = HideFlags.DontSave;
            }

            return frames;
        }

        internal void PlayStrike(TileTextView attacker, TileTextView target, bool counterattack = false) =>
            PlayStrike(attacker, target, SheetResourcePath, DurationSeconds, counterattack, useFixedTileSize: false);

        internal void PlayStrike(
            TileTextView attacker,
            TileTextView target,
            string sheetResourcePath,
            float durationSeconds,
            bool counterattack = false,
            bool useFixedTileSize = true,
            float fixedBaseSize = WhiteDiagonalSlashBaseSize,
            int frameCount = FrameCount)
        {
            if (attacker == null || target == null || !isActiveAndEnabled || !EnsureOverlay(attacker))
            {
                return;
            }

            var slot = counterattack ? 1 : 0;
            if (_strikes[slot] != null)
            {
                StopCoroutine(_strikes[slot]);
            }

            _impacts[slot].gameObject.SetActive(false);
            _strikes[slot] = StartCoroutine(Strike(attacker, target, sheetResourcePath, Mathf.Max(0.05f, durationSeconds), slot, _generation, useFixedTileSize, fixedBaseSize, Mathf.Max(1, frameCount)));
        }

        internal void Cancel()
        {
            _generation++;
            for (var i = 0; i < _strikes.Length; i++)
            {
                if (_strikes[i] != null)
                {
                    StopCoroutine(_strikes[i]);
                    _strikes[i] = null;
                }

                if (_impacts[i] != null)
                {
                    _impacts[i].gameObject.SetActive(false);
                }
            }
        }

        private void OnDisable()
        {
            Cancel();
        }

        private IEnumerator Strike(
            TileTextView attacker,
            TileTextView target,
            string sheetResourcePath,
            float durationSeconds,
            int slot,
            int generation,
            bool useFixedTileSize,
            float fixedBaseSize,
            int frameCount)
        {
            var sourceId = attacker.VisualRuntimeId;
            var targetId = target.VisualRuntimeId;
            var frames = GetFrames(sheetResourcePath, frameCount);
            var startedAt = Time.unscaledTime;
            var image = _impacts[slot];
            var initialized = false;
            try
            {
                while (Time.unscaledTime - startedAt < durationSeconds)
                {
                    var elapsed = Time.unscaledTime - startedAt;
                    if (generation != _generation || attacker == null || target == null ||
                        !attacker.isActiveAndEnabled || !target.isActiveAndEnabled ||
                        attacker.VisualRuntimeId != sourceId || target.VisualRuntimeId != targetId)
                    {
                        yield break;
                    }

                    if (!initialized)
                    {
                        if (useFixedTileSize)
                        {
                            var fixedWidth = Vector3.Distance(
                                _root.InverseTransformPoint(target.GetTileAnchorWorldPosition(Vector2.zero)),
                                _root.InverseTransformPoint(target.GetTileAnchorWorldPosition(new Vector2(fixedBaseSize, 0f))));
                            image.rectTransform.sizeDelta = Vector2.one * Mathf.Max(42f, fixedWidth);
                        }
                        else
                        {
                            var width = Vector3.Distance(
                                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.zero)),
                                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.right)));
                            image.rectTransform.sizeDelta = Vector2.one * Mathf.Max(42f, width * 1.05f);
                        }

                        image.rectTransform.localScale = new Vector3(
                            attacker.GetVisualWorldPosition().x <= target.GetVisualWorldPosition().x ? 1f : -1f,
                            1f,
                            1f);
                        initialized = true;
                    }

                    image.rectTransform.localPosition = _root.InverseTransformPoint(target.GetVisualImpactWorldPosition());
                    if (frames != null && frames.Count > 0)
                    {
                        var frameIndex = Mathf.Min(frames.Count - 1, Mathf.FloorToInt(elapsed / durationSeconds * frames.Count));
                        image.sprite = frames[frameIndex];
                        image.gameObject.SetActive(true);
                    }

                    yield return null;
                }
            }
            finally
            {
                if (image != null)
                {
                    image.gameObject.SetActive(false);
                }

                _strikes[slot] = null;
            }
        }

        private bool EnsureOverlay(TileTextView attacker)
        {
            if (_root != null)
            {
                return true;
            }

            var canvas = attacker.GetVisualRootCanvas();
            if (canvas == null)
            {
                return false;
            }

            var rootObject = new GameObject("SangunClawSlashVfx", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            _root = rootObject.GetComponent<RectTransform>();
            _root.SetParent(canvas.transform, false);
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero;
            _root.offsetMax = Vector2.zero;
            var effectCanvas = rootObject.GetComponent<Canvas>();
            effectCanvas.overrideSorting = true;
            effectCanvas.sortingOrder = 4905;
            var group = rootObject.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            for (var i = 0; i < _impacts.Length; i++)
            {
                var image = new GameObject(
                    i == 0 ? "ClawSlashAttack" : "ClawSlashCounter",
                    typeof(RectTransform),
                    typeof(Image)).GetComponent<Image>();
                image.rectTransform.SetParent(_root, false);
                image.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                image.raycastTarget = false;
                image.preserveAspect = true;
                image.gameObject.SetActive(false);
                _impacts[i] = image;
            }

            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            foreach (var frames in CachedFramesByPath.Values)
            {
                if (frames == null)
                {
                    continue;
                }

                foreach (var frame in frames)
                {
                    if (frame == null)
                    {
                        continue;
                    }

                    if (UnityEngine.Application.isPlaying)
                    {
                        Destroy(frame);
                    }
                    else
                    {
                        DestroyImmediate(frame);
                    }
                }
            }

            CachedFramesByPath.Clear();
        }
    }
}
