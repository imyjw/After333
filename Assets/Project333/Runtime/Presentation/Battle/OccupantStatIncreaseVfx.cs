using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // Non-blocking feedback for confirmed combat stat increases on any occupant.
    // Conditional attack from HP, resources or pack size is deliberately not a combat buff.
    [Flags]
    public enum OccupantStatIncreaseKind { None = 0, Attack = 1, MaxHealth = 2, Both = Attack | MaxHealth, Revive = 4 }

    public sealed class OccupantStatIncreaseVfx : MonoBehaviour
    {
        public const float DurationSeconds = 0.62f;
        public const float RipplePhaseEndNormalized = 0.66f;
        public const float RisingQiStartNormalized = 0.14f;
        public const float MaximumRippleAlpha = 0.50f;
        public const float MaximumRisingQiAlpha = 0.44f;
        public const int OverlaySortingOrder = 260; // Above occupant visual (250), strictly below OccupantStatBar (TileTextView.OccupantStatSortingOrder).

        private static Dictionary<string, Rect> s_manifest;
        private static readonly Dictionary<Sprite, Dictionary<string, Rect>> s_bounds =
            new Dictionary<Sprite, Dictionary<string, Rect>>();

        private readonly Vector3[] _corners = new Vector3[4];
        private readonly List<Track> _tracks = new List<Track>();
        private Dictionary<(PlayerId, string), StatSample> _previous = new Dictionary<(PlayerId, string), StatSample>();
        private Dictionary<(PlayerId, string), StatSample> _current = new Dictionary<(PlayerId, string), StatSample>();
        private readonly List<IncreaseCue> _cues = new List<IncreaseCue>();
        private bool _hasBaseline;

        private struct StatSample
        {
            public string CardId;
            public int Attack, MaxHp;
            public bool HasAvailableGrantedRevive;
        }

        private struct IncreaseCue
        {
            public PlayerId Owner;
            public string RuntimeId;
            public OccupantStatIncreaseKind Kind;
        }

        private sealed class Track
        {
            public PlayerId OwnerId;
            public OccupantStatIncreaseKind Kind;
            public TileTextView View;
            public TileView Tile;
            public BoardPresenter Board;
            public Image BodyImage;
            public RectTransform Root;
            public Canvas OverlayCanvas;
            public StatIncreaseQiGraphic Graphic;
            public string RuntimeId;
            public float StartedAt;
            public float ElapsedSeconds;
            public bool Playing;
            public Rect BodyRect;
            public float CellSide;

        }

        public bool IsPlaying
        {
            get { foreach (var track in _tracks) if (track.Playing) return true; return false; }
        }

        private Track GetTrack(PlayerId owner, string runtimeId = null)
        {
            foreach (var track in _tracks)
                if (track.Playing && track.OwnerId == owner && (runtimeId == null || track.RuntimeId == runtimeId)) return track;
            return null;
        }

        public bool IsPlayingFor(PlayerId owner, string runtimeId = null) => GetTrack(owner, runtimeId) != null;
        public string GetTargetRuntimeId(PlayerId owner) => GetTrack(owner)?.RuntimeId;
        public float GetElapsedSeconds(PlayerId owner) => GetTrack(owner)?.ElapsedSeconds ?? 0f;
        public float GetRippleAlpha(PlayerId owner) => GetTrack(owner)?.Graphic?.RippleAlpha ?? 0f;
        public float GetRisingQiAlpha(PlayerId owner) => GetTrack(owner)?.Graphic?.RisingQiAlpha ?? 0f;
        public float GetRippleHorizontalRadius(PlayerId owner) => GetTrack(owner)?.Graphic?.PrimaryRippleRadiusX ?? 0f;
        public float GetRisingQiCenterY(PlayerId owner) => GetTrack(owner)?.Graphic?.RisingQiCenterY ?? 0f;
        public Rect GetBodyRect(PlayerId owner) => GetTrack(owner)?.BodyRect ?? default;
        public Canvas GetOverlayCanvas(PlayerId owner, string runtimeId = null) => GetTrack(owner, runtimeId)?.OverlayCanvas;
        public StatIncreaseQiGraphic GetGraphic(PlayerId owner, string runtimeId = null) => GetTrack(owner, runtimeId)?.Graphic;
        public OccupantStatIncreaseKind GetIncreaseKind(PlayerId owner, string runtimeId) => GetTrack(owner, runtimeId)?.Kind ?? OccupantStatIncreaseKind.None;

        // Called AFTER the board has applied a confirmed local/projected state. Keep value
        // copies, since the local gateway mutates occupant instances in place.
        // Returns true when any occupant (summon or master, either side) gained attack in this state.
        public bool Observe(BattleState state, BoardPresenter board)
        {
            if (state == null || board == null) { Cancel(); return false; }
            _current.Clear();
            _cues.Clear();
            ObserveBoard(state.PlayerBoard);
            ObserveBoard(state.AIBoard);
            var swap = _previous; _previous = _current; _current = swap;
            _hasBaseline = true;
            var attackIncreased = false;
            foreach (var cue in _cues)
            {
                if ((cue.Kind & OccupantStatIncreaseKind.Attack) != 0) attackIncreased = true;
                var tiles = cue.Owner == PlayerId.Player ? board.PlayerTileViews : board.AITileViews;
                if (tiles == null) continue;
                foreach (var tile in tiles)
                {
                    if (tile == null || tile.CurrentOccupantRuntimeId != cue.RuntimeId) continue;
                    Play(tile.GetComponent<TileTextView>(), cue.RuntimeId, cue.Kind, board);
                    break;
                }
            }
            return attackIncreased;
        }

        private void ObserveBoard(Project333.Runtime.Domain.Board.BoardState board)
        {
            foreach (var occupant in board.EnumerateOccupants())
            {
                if (occupant == null || !occupant.IsAlive || string.IsNullOrEmpty(occupant.RuntimeId)) continue;
                var key = (occupant.OwnerId, occupant.RuntimeId);
                var value = new StatSample
                {
                    CardId = occupant.CardId,
                    Attack = occupant.BaseAttack,
                    MaxHp = occupant.MaxHp,
                    HasAvailableGrantedRevive = occupant.HasGrantedRevive && !occupant.ReviveUsed,
                };
                _current[key] = value;
                // A new identity/definition is a spawn/transform, not an increase to an
                // existing occupant. CurrentHp intentionally does not enter this comparison.
                if (!_hasBaseline || !_previous.TryGetValue(key, out var before) || before.CardId != value.CardId) continue;
                var kind = OccupantStatIncreaseKind.None;
                if (value.Attack > before.Attack) kind |= OccupantStatIncreaseKind.Attack;
                if (value.MaxHp > before.MaxHp) kind |= OccupantStatIncreaseKind.MaxHealth;
                if (value.HasAvailableGrantedRevive && !before.HasAvailableGrantedRevive) kind |= OccupantStatIncreaseKind.Revive;
                if (kind != OccupantStatIncreaseKind.None)
                    _cues.Add(new IncreaseCue { Owner = occupant.OwnerId, RuntimeId = occupant.RuntimeId, Kind = kind });
            }
        }

        public float Play(TileTextView view, string runtimeId, BoardPresenter board = null) =>
            Play(view, runtimeId, OccupantStatIncreaseKind.Attack, board);

        public float Play(TileTextView view, string runtimeId, OccupantStatIncreaseKind kind, BoardPresenter board = null)
        {
            if (!isActiveAndEnabled || view == null || !view.isActiveAndEnabled || string.IsNullOrEmpty(runtimeId) || kind == OccupantStatIncreaseKind.None) return 0f;
            if (string.IsNullOrEmpty(view.VisualRuntimeId)) view.Refresh();
            var tile = view.GetComponent<TileView>();
            if (tile == null) return 0f;
            var track = GetTrack(tile.OwnerId, runtimeId);
            if (track == null)
            {
                foreach (var reusable in _tracks) if (!reusable.Playing) { track = reusable; break; }
                if (track == null) { track = new Track(); _tracks.Add(track); }
            }
            CancelTrack(track);
            track.OwnerId = tile.OwnerId;
            track.Kind = kind;
            track.View = view; track.Tile = tile; track.Board = board;
            track.RuntimeId = runtimeId; track.BodyImage = view.OccupantVisualImage;
            if (!HasCurrentVisibleTarget(track)) { CancelTrack(track); return 0f; }
            var canvas = view.GetVisualRootCanvas();
            if (canvas == null || !canvas.isActiveAndEnabled) { CancelTrack(track); return 0f; }
            EnsureOverlay(track, canvas.rootCanvas != null ? canvas.rootCanvas : canvas);
            if (!UpdateTrackLayout(track)) { CancelTrack(track); return 0f; }
            track.StartedAt = Time.unscaledTime; track.ElapsedSeconds = 0f; track.Playing = true;
            track.Root.gameObject.SetActive(true);
            track.OverlayCanvas.overrideSorting = true;
            track.OverlayCanvas.sortingLayerID = canvas.sortingLayerID;
            track.OverlayCanvas.sortingOrder = OverlaySortingOrder;
            track.Graphic.Present(track.BodyRect, 0f, kind, track.CellSide);
            return DurationSeconds;
        }

        public void Sample(PlayerId owner, float elapsedSeconds)
        {
            foreach (var track in _tracks)
            {
                if (!track.Playing || track.OwnerId != owner) continue;
                track.StartedAt = Time.unscaledTime - Mathf.Max(0f, elapsedSeconds);
                UpdateTrack(track, Time.unscaledTime);
            }
            Canvas.ForceUpdateCanvases();
        }

        public void Cancel()
        {
            foreach (var track in _tracks) CancelTrack(track);
            _previous.Clear(); _current.Clear(); _cues.Clear(); _hasBaseline = false;
        }

        public void Cancel(PlayerId owner)
        {
            foreach (var track in _tracks) if (track.OwnerId == owner) CancelTrack(track);
        }

        private bool HasCurrentVisibleTarget(Track track)
        {
            if (track.Tile == null || track.Tile.CurrentOccupantRuntimeId != track.RuntimeId)
            {
                TryRebindMovedOccupantTile(track);
            }

            var occupant = track.Tile == null ? null : track.Tile.CurrentOccupant;
            if (track.View != null && string.IsNullOrEmpty(track.View.VisualRuntimeId) &&
                track.Tile != null && track.Tile.CurrentOccupantRuntimeId == track.RuntimeId)
            {
                track.View.Refresh();
            }

            track.BodyImage = track.View == null ? null : track.View.OccupantVisualImage;
            return track.View != null &&
                   track.View.isActiveAndEnabled &&
                   !track.View.IsDeathPresentation &&
                   track.Tile != null &&
                   track.Tile.CurrentOccupantRuntimeId == track.RuntimeId &&
                   track.View.VisualRuntimeId == track.RuntimeId &&
                   occupant != null &&
                   occupant.IsAlive &&
                   !occupant.IsSealbound &&
                   track.BodyImage != null &&
                   track.BodyImage.isActiveAndEnabled &&
                   track.BodyImage.sprite != null;
        }

        private static void TryRebindMovedOccupantTile(Track track)
        {
            if (track.Board == null || string.IsNullOrEmpty(track.RuntimeId))
            {
                return;
            }

            var tiles = track.OwnerId == PlayerId.Player
                ? track.Board.PlayerTileViews
                : track.Board.AITileViews;
            if (tiles == null)
            {
                return;
            }

            foreach (var candidate in tiles)
            {
                if (candidate == null || candidate.CurrentOccupantRuntimeId != track.RuntimeId)
                {
                    continue;
                }

                var occupant = candidate.CurrentOccupant;
                var candidateView = candidate.GetComponent<TileTextView>();
                if (occupant != null && occupant.IsAlive && candidateView != null)
                {
                    track.Tile = candidate;
                    track.View = candidateView;
                    if (candidateView.VisualRuntimeId != track.RuntimeId ||
                        candidateView.OccupantVisualImage == null ||
                        candidateView.OccupantVisualImage.sprite == null)
                    {
                        candidateView.SetTile(candidate.Title, candidate.Content, true);
                        candidateView.PlayIdleAnimation();
                    }

                    track.BodyImage = candidateView.OccupantVisualImage;
                    return;
                }
            }
        }

        private static void EnsureOverlay(Track track, Canvas rootCanvas)
        {
            if (track.Root == null)
            {
                var hostName = "StatIncreaseOverlay_" + track.RuntimeId;
                var host = new GameObject(hostName, typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
                host.SetActive(false);
                track.Root = host.GetComponent<RectTransform>();
                track.OverlayCanvas = host.GetComponent<Canvas>();
                var group = host.GetComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;

                var graphicNode = new GameObject("StatIncreaseQiAura", typeof(RectTransform), typeof(CanvasRenderer));
                var graphicRect = graphicNode.GetComponent<RectTransform>();
                graphicRect.SetParent(track.Root, false);
                graphicRect.anchorMin = Vector2.zero;
                graphicRect.anchorMax = Vector2.one;
                graphicRect.offsetMin = Vector2.zero;
                graphicRect.offsetMax = Vector2.zero;
                track.Graphic = graphicNode.AddComponent<StatIncreaseQiGraphic>();
                track.Graphic.raycastTarget = false;
            }

            track.Root.SetParent(rootCanvas.transform, false);
            track.Root.anchorMin = Vector2.zero;
            track.Root.anchorMax = Vector2.one;
            track.Root.offsetMin = Vector2.zero;
            track.Root.offsetMax = Vector2.zero;
            track.Root.localScale = Vector3.one;
            track.Root.localRotation = Quaternion.identity;
            track.OverlayCanvas.overrideSorting = true;
            track.OverlayCanvas.sortingLayerID = rootCanvas.sortingLayerID;
            track.OverlayCanvas.sortingOrder = OverlaySortingOrder;
        }

        private bool UpdateTrackLayout(Track track)
        {
            if (!HasCurrentVisibleTarget(track) ||
                track.Root == null ||
                track.Root.parent == null ||
                !track.Root.parent.gameObject.activeInHierarchy ||
                track.Root.rect.width <= 0f ||
                track.Root.rect.height <= 0f)
            {
                return false;
            }

            track.BodyImage = track.View.OccupantVisualImage;
            var opaque = ResolveBodyBounds(
                track.BodyImage.sprite,
                track.View.VisualControllerName,
                track.Tile.CurrentOccupantCardId);
            if (opaque.width <= 0f || opaque.height <= 0f)
            {
                return false;
            }

            var draw = track.BodyImage.GetPixelAdjustedRect();
            if (track.BodyImage.preserveAspect)
            {
                var spriteSize = track.BodyImage.sprite.rect.size;
                if (spriteSize.x > 0f && spriteSize.y > 0f)
                {
                    var scale = Mathf.Min(draw.width / spriteSize.x, draw.height / spriteSize.y);
                    var size = spriteSize * scale;
                    draw = new Rect(draw.center - size * 0.5f, size);
                }
            }

            var localMin = draw.min + Vector2.Scale(opaque.min, draw.size);
            var localMax = draw.min + Vector2.Scale(opaque.max, draw.size);
            _corners[0] = track.BodyImage.rectTransform.TransformPoint(new Vector3(localMin.x, localMin.y));
            _corners[1] = track.BodyImage.rectTransform.TransformPoint(new Vector3(localMin.x, localMax.y));
            _corners[2] = track.BodyImage.rectTransform.TransformPoint(new Vector3(localMax.x, localMax.y));
            _corners[3] = track.BodyImage.rectTransform.TransformPoint(new Vector3(localMax.x, localMin.y));

            var minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (var corner in _corners)
            {
                var point = (Vector2)track.Root.InverseTransformPoint(corner);
                minimum = Vector2.Min(minimum, point);
                maximum = Vector2.Max(maximum, point);
            }

            track.BodyRect = Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
            // Uniform aura size (user decision 2026-11-25): one art pixel of the tile's visual cell, the same square
            // every unit sprite and character VFX is laid out in, so the aura no longer scales with the body.
            track.CellSide = Vector2.Distance(
                track.Root.InverseTransformPoint(track.View.GetVisualNormalizedWorldPosition(Vector2.zero)),
                track.Root.InverseTransformPoint(track.View.GetVisualNormalizedWorldPosition(Vector2.right)));
            return track.BodyRect.width > 1f && track.BodyRect.height > 1f;
        }

        private static Rect ResolveBodyBounds(Sprite sprite, string controllerName, string cardId)
        {
            var key = string.IsNullOrEmpty(controllerName) ? cardId ?? string.Empty : controllerName;
            if (!s_bounds.TryGetValue(sprite, out var byKey))
            {
                byKey = new Dictionary<string, Rect>(StringComparer.Ordinal);
                s_bounds.Add(sprite, byKey);
            }

            if (byKey.TryGetValue(key, out var cached))
            {
                return cached;
            }

            if (s_manifest == null)
            {
                s_manifest = new Dictionary<string, Rect>(StringComparer.Ordinal);
                var asset = Resources.Load<StatusSpriteBoundsAsset>(ActionDebuffStatusVfx.BoundsResourcePath);
                if (asset != null && asset.Entries != null)
                {
                    foreach (var entry in asset.Entries)
                    {
                        if (entry == null || string.IsNullOrEmpty(entry.VisualKey)) continue;
                        s_manifest[StatusSpriteBoundsAsset.CreateKey(
                            entry.VisualKey,
                            entry.TextureName,
                            entry.SpriteName,
                            entry.SpriteRect)] = entry.NormalizedBounds;
                    }
                }
            }

            var lookup = StatusSpriteBoundsAsset.CreateKey(key, sprite.texture.name, sprite.name, sprite.rect);
            if (!s_manifest.TryGetValue(lookup, out var result))
            {
                lookup = StatusSpriteBoundsAsset.CreateKey(cardId ?? string.Empty, sprite.texture.name, sprite.name, sprite.rect);
                if (!s_manifest.TryGetValue(lookup, out result))
                {
                    lookup = StatusSpriteBoundsAsset.CreateKey("unit:Assets/Unit/" + key, sprite.texture.name, sprite.name, sprite.rect);
                    if (!s_manifest.TryGetValue(lookup, out result))
                    {
                        lookup = StatusSpriteBoundsAsset.CreateKey("unit:Assets/Unit/Master", sprite.texture.name, sprite.name, sprite.rect);
                        if (!s_manifest.TryGetValue(lookup, out result))
                        {
                            result = ReadSpriteOpaqueBounds(sprite);
                        }
                    }
                }
            }

            if (result.width <= 0f || result.height <= 0f || (result.width >= 0.98f && result.height >= 0.98f))
            {
                result = new Rect(0.390625f, 0.0625f, 0.21875f, 0.296875f);
            }

            byKey.Add(key, result);
            return result;
        }

        private static Rect ReadSpriteOpaqueBounds(Sprite sprite, byte minimumAlpha = 16)
        {
            if (!sprite.texture.isReadable || sprite.packed)
            {
                var bounds = sprite.bounds;
                var rect = sprite.rect;
                var min = (Vector2)bounds.min * sprite.pixelsPerUnit + sprite.pivot;
                var max = (Vector2)bounds.max * sprite.pixelsPerUnit + sprite.pivot;
                return Rect.MinMaxRect(
                    Mathf.Clamp01(min.x / rect.width),
                    Mathf.Clamp01(min.y / rect.height),
                    Mathf.Clamp01(max.x / rect.width),
                    Mathf.Clamp01(max.y / rect.height));
            }

            var pixels = sprite.texture.GetPixels32();
            var r = sprite.rect;
            var width = Mathf.RoundToInt(r.width);
            var height = Mathf.RoundToInt(r.height);
            var x0 = Mathf.RoundToInt(r.x);
            var y0 = Mathf.RoundToInt(r.y);
            var minX = width;
            var minY = height;
            var maxX = -1;
            var maxY = -1;
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var index = (y0 + y) * sprite.texture.width + x0 + x;
                if (index < 0 || index >= pixels.Length || pixels[index].a < minimumAlpha) continue;
                minX = Mathf.Min(minX, x);
                minY = Mathf.Min(minY, y);
                maxX = Mathf.Max(maxX, x);
                maxY = Mathf.Max(maxY, y);
            }

            return maxX < minX
                ? new Rect(0f, 0f, 1f, 1f)
                : Rect.MinMaxRect(
                    (float)minX / width,
                    (float)minY / height,
                    (float)(maxX + 1) / width,
                    (float)(maxY + 1) / height);
        }

        private void LateUpdate()
        {
            var now = Time.unscaledTime;
            foreach (var track in _tracks) UpdateTrack(track, now);
        }

        private void UpdateTrack(Track track, float now)
        {
            if (!track.Playing)
            {
                return;
            }

            var age = Mathf.Max(0f, now - track.StartedAt);
            track.ElapsedSeconds = age;
            if (age >= DurationSeconds)
            {
                CancelTrack(track);
                return;
            }

            if (!UpdateTrackLayout(track))
            {
                CancelTrack(track);
                return;
            }

            track.Graphic.Present(track.BodyRect, age / DurationSeconds, track.Kind, track.CellSide);
        }

        private static void CancelTrack(Track track)
        {
            track.Playing = false;
            track.Kind = OccupantStatIncreaseKind.None;
            track.View = null;
            track.Tile = null;
            track.Board = null;
            track.BodyImage = null;
            track.RuntimeId = null;
            track.ElapsedSeconds = 0f;
            if (track.Graphic != null)
            {
                track.Graphic.ClearEffect();
            }

            if (track.Root != null)
            {
                track.Root.gameObject.SetActive(false);
            }
        }

        private void OnDisable() => Cancel();

        private void OnDestroy()
        {
            Cancel();
            foreach (var track in _tracks)
            {
                if (track.Root == null) continue;
                if (UnityEngine.Application.isPlaying) Destroy(track.Root.gameObject);
                else DestroyImmediate(track.Root.gameObject);
                track.Root = null;
                track.OverlayCanvas = null;
                track.Graphic = null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            s_manifest = null;
            s_bounds.Clear();
        }
    }

    // Pixel-art aura sheets per colour (Presentation/StatIncrease/{Attack,Health,Both}, 10 frames each,
    // 40x52 native cells). Size is uniform for every unit (user decision 2026-11-25): one aura pixel = one art pixel
    // of the 64 px unit cell (tile visual cell / 64). The aura's foot line (native y 44) sits on the occupant's
    // body bottom and it is centred on the body horizontally; only the size ignores the body. The phase metrics below follow the same timeline the sheets were drawn on
    // (ground burst for t < RipplePhaseEnd, rising elements from RisingQiStart).
    public sealed class StatIncreaseQiGraphic : MaskableGraphic
    {
        public const string ResourceFolder = "Project333/Presentation/StatIncrease/";
        public const int FrameCount = 10;
        private const float NativeWidth = 40f, NativeHeight = 52f, NativeFootY = 44f;
        private const float NativeBodyWidth = 14f, NativeBodyHeight = 20f;
        public const float UnitCellArtPixels = 64f;

        private static readonly Dictionary<OccupantStatIncreaseKind, Sprite[]> s_frames =
            new Dictionary<OccupantStatIncreaseKind, Sprite[]>();

        private Rect _bodyRect;
        private float _cellSide;
        private float _normalizedTime = 1f;
        private OccupantStatIncreaseKind _kind = OccupantStatIncreaseKind.Attack;
        private Sprite _sprite;

        public override Texture mainTexture => _sprite != null ? _sprite.texture : Texture2D.whiteTexture;

        public float NormalizedTime => _normalizedTime;
        public float RippleAlpha { get; private set; }
        public float RisingQiAlpha { get; private set; }
        public float PrimaryRippleRadiusX { get; private set; }
        public float RisingQiCenterY { get; private set; }
        public Sprite CurrentFrame => _sprite;

        // Representative hue of the current sheet (ENDESGA red / green / gold / purple).
        public Color PrimaryColor =>
            _kind == OccupantStatIncreaseKind.Revive ? new Color(0.792f, 0.322f, 0.788f, 1f) :
            _kind == OccupantStatIncreaseKind.MaxHealth ? new Color(0.353f, 0.773f, 0.310f, 1f) :
            _kind == OccupantStatIncreaseKind.Both ? new Color(1.000f, 0.784f, 0.145f, 1f) :
            new Color(0.918f, 0.196f, 0.235f, 1f);

        private static OccupantStatIncreaseKind NormalizeKind(OccupantStatIncreaseKind kind)
        {
            if (kind == OccupantStatIncreaseKind.Revive) return OccupantStatIncreaseKind.Revive;
            var statKind = kind & OccupantStatIncreaseKind.Both;
            if (statKind == OccupantStatIncreaseKind.MaxHealth || statKind == OccupantStatIncreaseKind.Both)
                return statKind;
            if ((kind & OccupantStatIncreaseKind.Revive) != 0)
                return OccupantStatIncreaseKind.Revive;
            return OccupantStatIncreaseKind.Attack;
        }

        public static IReadOnlyList<Sprite> GetFrames(OccupantStatIncreaseKind kind)
        {
            kind = NormalizeKind(kind);
            if (s_frames.TryGetValue(kind, out var cached) && cached != null && cached.Length > 0 && cached[0] != null)
                return cached;
            var name = kind == OccupantStatIncreaseKind.Revive ? "Revive" :
                kind == OccupantStatIncreaseKind.MaxHealth ? "Health" :
                kind == OccupantStatIncreaseKind.Both ? "Both" : "Attack";
            var frames = Resources.LoadAll<Sprite>(ResourceFolder + name);
            Array.Sort(frames, (a, b) => FrameIndex(a).CompareTo(FrameIndex(b)));
            s_frames[kind] = frames;
            return frames;
        }

        private static int FrameIndex(Sprite sprite)
        {
            var name = sprite.name;
            var underscore = name.LastIndexOf('_');
            return underscore >= 0 && int.TryParse(name.Substring(underscore + 1), out var index) ? index : 0;
        }

        /// <param name="cellSide">Side of the tile's visual cell (same space as bodyRect); fixes the aura size.
        /// 0 falls back to fitting the body (legacy).</param>
        public void Present(Rect bodyRect, float normalizedTime, OccupantStatIncreaseKind kind, float cellSide = 0f)
        {
            _cellSide = cellSide;
            _kind = NormalizeKind(kind);
            _bodyRect = bodyRect;
            _normalizedTime = Mathf.Clamp01(normalizedTime);
            var frames = GetFrames(_kind);
            _sprite = frames.Count == 0 || _normalizedTime >= 1f
                ? null
                : frames[Mathf.Min(frames.Count - 1, Mathf.FloorToInt(_normalizedTime * frames.Count))];
            UpdateMetrics();
            SetMaterialDirty();
            SetVerticesDirty();
        }

        public void ClearEffect()
        {
            _normalizedTime = 1f;
            _sprite = null;
            RippleAlpha = 0f;
            RisingQiAlpha = 0f;
            PrimaryRippleRadiusX = 0f;
            RisingQiCenterY = 0f;
            SetVerticesDirty();
        }

        private void UpdateMetrics()
        {
            if (_normalizedTime >= 1f || _bodyRect.width <= 0f || _bodyRect.height <= 0f)
            {
                RippleAlpha = 0f;
                RisingQiAlpha = 0f;
                PrimaryRippleRadiusX = 0f;
                RisingQiCenterY = 0f;
                return;
            }

            if (_normalizedTime < OccupantStatIncreaseVfx.RipplePhaseEndNormalized)
            {
                var p = Mathf.Clamp01(_normalizedTime / OccupantStatIncreaseVfx.RipplePhaseEndNormalized);
                var ease = 1f - (1f - p) * (1f - p);
                var scale = PixelScale();
                PrimaryRippleRadiusX = (7f + 10f * ease) * scale;
                var fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p / 0.18f));
                var fadeOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.32f, 1f, p));
                RippleAlpha = OccupantStatIncreaseVfx.MaximumRippleAlpha * fadeIn * fadeOut;
            }
            else
            {
                PrimaryRippleRadiusX = 0f;
                RippleAlpha = 0f;
            }

            if (_normalizedTime >= OccupantStatIncreaseVfx.RisingQiStartNormalized)
            {
                var q = Mathf.Clamp01(
                    (_normalizedTime - OccupantStatIncreaseVfx.RisingQiStartNormalized) /
                    (1f - OccupantStatIncreaseVfx.RisingQiStartNormalized));
                var fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(q / 0.22f));
                var fadeOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.48f, 1f, q));
                RisingQiAlpha = OccupantStatIncreaseVfx.MaximumRisingQiAlpha * fadeIn * fadeOut;
                var footY = _bodyRect.yMin + _bodyRect.height * 0.06f;
                var topY = _bodyRect.yMax + _bodyRect.height * 0.06f;
                RisingQiCenterY = Mathf.Lerp(footY + _bodyRect.height * 0.12f, topY - _bodyRect.height * 0.04f, Mathf.SmoothStep(0f, 1f, q));
            }
            else
            {
                RisingQiAlpha = 0f;
                RisingQiCenterY = 0f;
            }
        }

        // UI units per native pixel: one art pixel of the unit cell (uniform for every unit).
        public float PixelScale() =>
            _cellSide > 0f
                ? _cellSide / UnitCellArtPixels
                : Mathf.Max(_bodyRect.width / NativeBodyWidth, _bodyRect.height / NativeBodyHeight);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_sprite == null || _normalizedTime >= 1f || _bodyRect.width <= 1f || _bodyRect.height <= 1f)
            {
                return;
            }

            var scale = PixelScale();
            var width = NativeWidth * scale;
            var height = NativeHeight * scale;
            var left = _bodyRect.center.x - width * 0.5f;
            var bottom = _bodyRect.yMin - (NativeHeight - NativeFootY) * scale;
            var texture = _sprite.texture;
            var uv = _sprite.textureRect;
            var u0 = uv.xMin / texture.width;
            var u1 = uv.xMax / texture.width;
            var v0 = uv.yMin / texture.height;
            var v1 = uv.yMax / texture.height;
            var tint = color;
            vh.AddVert(new Vector3(left, bottom), tint, new Vector2(u0, v0));
            vh.AddVert(new Vector3(left, bottom + height), tint, new Vector2(u0, v1));
            vh.AddVert(new Vector3(left + width, bottom + height), tint, new Vector2(u1, v1));
            vh.AddVert(new Vector3(left + width, bottom), tint, new Vector2(u1, v0));
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetFrameCache() => s_frames.Clear();
    }
}
