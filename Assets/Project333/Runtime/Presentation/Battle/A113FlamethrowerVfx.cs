using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    /// <summary>
    /// A-113 (Flamethrower Optimus) dedicated flamethrower stream VFX:
    /// - Piercing long stream (FlameOptimusPierceVfx, 6f 896x224) when attacking a front-row target that has a rear-row occupant behind it.
    /// - Single-target stream (FlameOptimusSingleVfx, 6f 512x192) when only a single target (front or rear) exists, or during counterattacks.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class A113FlamethrowerVfx : MonoBehaviour
    {
        public const string CardId = "A-113";
        public const string SingleSheetResourcePath = "Project333/Presentation/A-113/FlameOptimusSingleVfx";
        public const string PierceSheetResourcePath = "Project333/Presentation/A-113/FlameOptimusPierceVfx";
        public const int FrameCount = 6;

        public const float WindupDuration = 0.16666667f; // 2 frames at 12fps (Attack[0..1]) before muzzle fires on Attack[2]
        public const float StreamDuration = 0.45f;
        public const float TotalDuration = WindupDuration + StreamDuration;

        // Normalized inlet/outlet coordinates inside each horizontal flamethrower sheet
        public const float SingleInlet = 3f / 64f;
        public const float SingleOutlet = 54f / 64f;
        public const float SingleAspect = 24f / 64f;

        public const float PierceInlet = 3f / 112f;
        public const float PierceFront = 52f / 112f;
        public const float PierceRear = 98f / 112f;
        public const float PierceAspect = 28f / 112f;

        public static readonly Vector2 MuzzleAnchor = new Vector2(0.70f, 0.19f);
        public const float StandOff = 0.45f;

        private static Sprite[] _singleFrames;
        private static Sprite[] _pierceFrames;

        private RectTransform _root;
        private readonly Image[] _flames = new Image[2];
        private readonly Coroutine[] _strikes = new Coroutine[2];
        private int _generation;

        public static Sprite[] SingleFrames
        {
            get
            {
                if (_singleFrames == null)
                {
                    var tex = Resources.Load<Texture2D>(SingleSheetResourcePath);
                    if (tex != null) _singleFrames = SliceFrames(tex, FrameCount);
                }

                return _singleFrames;
            }
        }

        public static Sprite[] PierceFrames
        {
            get
            {
                if (_pierceFrames == null)
                {
                    var tex = Resources.Load<Texture2D>(PierceSheetResourcePath);
                    if (tex != null) _pierceFrames = SliceFrames(tex, FrameCount);
                }

                return _pierceFrames;
            }
        }

        public static bool ShouldUsePierceStream(TileTextView frontTile, TileTextView rearTile, int targetRow, bool canPierce)
        {
            return canPierce &&
                   targetRow == 0 &&
                   frontTile != null &&
                   rearTile != null &&
                   !string.IsNullOrEmpty(frontTile.VisualRuntimeId) &&
                   !string.IsNullOrEmpty(rearTile.VisualRuntimeId);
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

        internal void PlayStrike(
            TileTextView attacker,
            TileTextView primaryTarget,
            TileTextView rearTarget,
            bool pierceToRear,
            bool counterattack = false)
        {
            if (attacker == null || primaryTarget == null || !isActiveAndEnabled || !EnsureOverlay(attacker))
            {
                return;
            }

            var slot = counterattack ? 1 : 0;
            if (_strikes[slot] != null)
            {
                StopCoroutine(_strikes[slot]);
            }

            _flames[slot].gameObject.SetActive(false);
            var usePierce = !counterattack && pierceToRear && rearTarget != null;
            _strikes[slot] = StartCoroutine(Strike(attacker, primaryTarget, usePierce ? rearTarget : primaryTarget, usePierce, slot, _generation));
        }

        internal static Vector3 GetMeleeContactPosition(TileTextView attacker, TileTextView target, Vector3 baseContact)
        {
            if (attacker == null || target == null) return baseContact;
            var center = attacker.GetVisualWorldPosition();
            var muzzle = attacker.GetVisualNormalizedWorldPosition(MuzzleAnchor);
            var facing = attacker.GetVisualNormalizedWorldPosition(Vector2.right) -
                         attacker.GetVisualNormalizedWorldPosition(Vector2.zero);
            var targetBody = target.GetVisualImpactWorldPosition();
            var axis = facing.normalized;
            var desired = targetBody - axis * facing.magnitude * StandOff - (muzzle - center);
            return baseContact + Vector3.Project(desired - baseContact, axis);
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

                if (_flames[i] != null)
                {
                    _flames[i].gameObject.SetActive(false);
                }
            }
        }

        private void OnDisable()
        {
            Cancel();
        }

        private IEnumerator Strike(
            TileTextView attacker,
            TileTextView primaryTarget,
            TileTextView endTarget,
            bool usePierce,
            int slot,
            int generation)
        {
            var sourceId = attacker.VisualRuntimeId;
            var primaryId = primaryTarget.VisualRuntimeId;
            var frames = usePierce ? PierceFrames : SingleFrames;
            var inlet = usePierce ? PierceInlet : SingleInlet;
            var outlet = usePierce ? PierceRear : SingleOutlet;
            var aspect = usePierce ? PierceAspect : SingleAspect;
            var image = _flames[slot];
            image.rectTransform.pivot = new Vector2(inlet, 0.5f);

            var startedAt = Time.unscaledTime;
            try
            {
                while (Time.unscaledTime - startedAt < TotalDuration)
                {
                    if (generation != _generation || attacker == null || primaryTarget == null || endTarget == null ||
                        !attacker.isActiveAndEnabled || !primaryTarget.isActiveAndEnabled || !endTarget.isActiveAndEnabled ||
                        attacker.VisualRuntimeId != sourceId || primaryTarget.VisualRuntimeId != primaryId)
                    {
                        yield break;
                    }

                    var elapsed = Time.unscaledTime - startedAt;
                    if (elapsed >= WindupDuration)
                    {
                        PlaceFlame(image.rectTransform, attacker, endTarget, inlet, outlet, aspect);
                        if (frames != null && frames.Length > 0)
                        {
                            var idx = Mathf.Min(frames.Length - 1, Mathf.FloorToInt((elapsed - WindupDuration) / StreamDuration * frames.Length));
                            image.sprite = frames[idx];
                            image.gameObject.SetActive(true);
                        }
                    }

                    yield return null;
                }
            }
            finally
            {
                if (image != null) image.gameObject.SetActive(false);
                _strikes[slot] = null;
            }
        }

        private void PlaceFlame(RectTransform flame, TileTextView attacker, TileTextView endTarget, float inlet, float outlet, float aspect)
        {
            var start = _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(MuzzleAnchor));
            var end = _root.InverseTransformPoint(endTarget.GetVisualImpactWorldPosition());
            var direction = end - start;
            var cellWidth = Vector3.Distance(
                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.zero)),
                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.right)));
            var length = Mathf.Max(48f, direction.magnitude / Mathf.Max(0.1f, outlet - inlet));
            var height = Mathf.Max(length * aspect, cellWidth * 0.42f);
            flame.localPosition = start;
            flame.sizeDelta = new Vector2(length, height);
            flame.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        private bool EnsureOverlay(TileTextView attacker)
        {
            var canvas = attacker.GetVisualRootCanvas();
            if (canvas == null) return false;
            if (_root != null)
            {
                if (_root.parent != canvas.transform)
                {
                    _root.SetParent(canvas.transform, false);
                }

                return true;
            }

            var rootObject = new GameObject("A113FlamethrowerVfx", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            _root = rootObject.GetComponent<RectTransform>();
            _root.SetParent(canvas.transform, false);
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero;
            _root.offsetMax = Vector2.zero;

            var effectCanvas = rootObject.GetComponent<Canvas>();
            effectCanvas.overrideSorting = true;
            effectCanvas.sortingOrder = 4906;

            var group = rootObject.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            for (var i = 0; i < _flames.Length; i++)
            {
                var image = new GameObject(
                    i == 0 ? "A113FlameAttack" : "A113FlameCounter",
                    typeof(RectTransform),
                    typeof(Image)).GetComponent<Image>();
                image.rectTransform.SetParent(_root, false);
                image.rectTransform.pivot = new Vector2(SingleInlet, 0.5f);
                image.raycastTarget = false;
                image.preserveAspect = false;
                image.gameObject.SetActive(false);
                _flames[i] = image;
            }

            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            DestroyFrames(_singleFrames);
            DestroyFrames(_pierceFrames);
            _singleFrames = null;
            _pierceFrames = null;
        }

        private static void DestroyFrames(Sprite[] frames)
        {
            if (frames == null) return;
            for (var i = 0; i < frames.Length; i++)
            {
                if (frames[i] == null) continue;
                if (UnityEngine.Application.isPlaying) Destroy(frames[i]);
                else DestroyImmediate(frames[i]);
            }
        }
    }
}
